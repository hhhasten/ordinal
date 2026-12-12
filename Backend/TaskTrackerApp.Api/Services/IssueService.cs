using Microsoft.EntityFrameworkCore;
using TaskTrackerApp.Api.Data;
using TaskTrackerApp.Api.DTOs;
using TaskTrackerApp.Api.Entities;
using TaskTrackerApp.Api.Enums;
using TaskTrackerApp.Api.Exceptions;

namespace TaskTrackerApp.Api.Services;

public partial class IssueService(AppDbContext context, ILogger<IssueService> logger) : IIssueService
{
    public async Task<IssueResponse> CreateAsync(CreateIssueRequest request, int userId)
    {
        var boardExists = await context.Boards.AnyAsync(b => b.Id == request.BoardId && b.UserId == userId);
        if (!boardExists)
            throw new NotFoundException($"Board with ID {request.BoardId} does not exist or access denied");

        var maxOrder = await context.Issues
            .Where(i => i.BoardId == request.BoardId)
            .Select(i => (double?)i.Order)
            .MaxAsync() ?? 0.0;

        var issue = new Issue() {
            Title = request.Title,
            Description = request.Description ?? string.Empty,
            BoardId = request.BoardId,
            Status = request.Status,
            Order = maxOrder + 1000.0
        };
        
        context.Issues.Add(issue);
        await context.SaveChangesAsync();
        LogIssueCreated(issue.Id, issue.Title, issue.BoardId);
        
        return MapIssueResponse(issue);
    }
    
    public async Task<IssueResponse> GetAsync(int id, int userId)
    {
        var issue = await GetIssueAndCheckAccessAsync(id, userId);
        
        return MapIssueResponse(issue);
    }
    
    public async Task<List<IssueResponse>> GetByBoardIdAsync(int boardId, int userId)
    {
        var boardExists = await context.Boards.AnyAsync(b => b.Id == boardId && b.UserId == userId);
        
        if (!boardExists)
            throw new NotFoundException($"Board with ID {boardId} does not exist or access denied");
        
        return await context.Issues
            .Where(i => i.BoardId == boardId)
            .OrderBy(i => i.Order)
            .Select(i => new IssueResponse(i.Id, i.Title, i.Description, i.Status.ToString(), i.Order))
            .ToListAsync();
    }
    
    public async Task DeleteAsync(int id, int userId)
    {
        var issue = await GetIssueAndCheckAccessAsync(id, userId);

        context.Issues.Remove(issue);
        await context.SaveChangesAsync();
        LogIssueDeleted(issue.Id, issue.Title, issue.BoardId);
    }
    
    public async Task<IssueResponse> UpdateAsync(int id, UpdateIssueRequest request, int userId)
    {
        var issue = await GetIssueAndCheckAccessAsync(id, userId);

        issue.Title = request.Title;
        issue.Description = request.Description;
        await context.SaveChangesAsync();

        return MapIssueResponse(issue);
    }
    
    public async Task<IssueResponse> MoveAsync(int id, MoveIssueRequest request, int userId)
    {
        var issue = await GetIssueAndCheckAccessAsync(id, userId);

        double newOrder = ( request.PrevOrder, request.NextOrder ) switch {
            (null, {} next) => next / 2.0,
            ({} prev, null) => prev + 1000.0,
            (null, null) => 1000.0,
            ({} prev, {} next) => (prev + next) / 2.0
        };

        issue.Order = newOrder;
        issue.Status = request.NewStatus;

        await context.SaveChangesAsync();
        
        return MapIssueResponse(issue);
    }

    [LoggerMessage(
        Level = LogLevel.Debug,
        Message = "Issue {id} \"{title}\" was deleted successfully from board {boardId}")]
    public partial void LogIssueDeleted(int id, string title, int boardId);
    
    [LoggerMessage(
        Level = LogLevel.Debug,
        Message = "Issue {id} \"{title}\" was created in board {boardId}")]
    public partial void LogIssueCreated(int id, string title, int boardId);
    
    private static IssueResponse MapIssueResponse(Issue issue)
        => new IssueResponse(issue.Id, issue.Title, issue.Description, issue.Status.ToString(), issue.Order);
    
    private async Task<Issue> GetIssueAndCheckAccessAsync(int id, int userId)
    {
        var issue = await context.Issues
            .Include(i => i.Board)
            .FirstOrDefaultAsync(i => i.Id == id && i.Board!.UserId == userId);

        if (issue is null)
            throw new NotFoundException($"Issue with ID {id} does not exist or access denied");

        return issue;
    }
}