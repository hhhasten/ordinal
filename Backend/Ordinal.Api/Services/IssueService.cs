using Microsoft.EntityFrameworkCore;
using Ordinal.Api.Data;
using Ordinal.Api.DTOs;
using Ordinal.Api.Entities;
using Ordinal.Api.Enums;
using Ordinal.Api.Exceptions;

namespace Ordinal.Api.Services;

public partial class IssueService(AppDbContext context, ILogger<IssueService> logger) : IIssueService
{
    private const double OrderGap = 1000.0;

    public async Task<IssueResponse> CreateAsync(CreateIssueRequest request, int userId)
    {
        var boardExists = await context.Boards.AnyAsync(b => b.Id == request.BoardId && b.UserId == userId);
        if (!boardExists)
            throw new NotFoundException($"Board with ID {request.BoardId} does not exist or access denied");

        var maxOrder = await context.Issues
            .Where(i => i.BoardId == request.BoardId && i.Status == request.Status)
            .Select(i => (double?)i.Order)
            .MaxAsync() ?? 0.0;

        var issue = new Issue
        {
            Title = request.Title,
            Description = request.Description ?? string.Empty,
            BoardId = request.BoardId,
            Status = request.Status,
            Order = maxOrder + OrderGap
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
            .ThenBy(i => i.Id)
            .Select(i => new IssueResponse(i.Id, i.Title, i.Description, i.Status.ToString(), i.Order, i.Version))
            .ToListAsync();
    }

    public async Task DeleteAsync(int id, int userId)
    {
        var issue = await GetIssueAndCheckAccessAsync(id, userId);

        context.Issues.Remove(issue);
        await context.SaveChangesAsync();
        LogIssueDeleted(issue.Id, issue.Title, issue.BoardId);
    }

    public async Task<IssueResponse> UpdateAsync(int id, UpdateIssueRequest request, int userId, uint? expectedVersion = null)
    {
        var issue = await GetIssueAndCheckAccessAsync(id, userId);
        ApplyExpectedVersion(issue, expectedVersion);

        issue.Title = request.Title;
        issue.Description = request.Description;
        await PersistChangesAsync();

        return MapIssueResponse(issue);
    }

    public async Task<IssueResponse> MoveAsync(int id, MoveIssueRequest request, int userId, uint? expectedVersion = null)
    {
        var newStatus = request.NewStatus
                        ?? throw new BadRequestException("New status is required");

        var issue = await GetIssueAndCheckAccessAsync(id, userId);
        ApplyExpectedVersion(issue, expectedVersion);

        issue.Order = await ResolveOrderAsync(issue, newStatus, request.BeforeId, request.AfterId);
        issue.Status = newStatus;

        await PersistChangesAsync();

        return MapIssueResponse(issue);
    }

    private async Task PersistChangesAsync()
    {
        try
        {
            await context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new PreconditionFailedException(
                "The issue was changed by someone else. Reload it and retry with the current version.");
        }
    }

    private void ApplyExpectedVersion(Issue issue, uint? expectedVersion)
    {
        if (expectedVersion is null)
            return;

        context.Entry(issue).Property(i => i.Version).OriginalValue = expectedVersion.Value;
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
        => new IssueResponse(issue.Id, issue.Title, issue.Description, issue.Status.ToString(), issue.Order, issue.Version);

    private async Task<Issue> GetIssueAndCheckAccessAsync(int id, int userId)
    {
        var issue = await context.Issues
            .Include(i => i.Board)
            .FirstOrDefaultAsync(i => i.Id == id && i.Board!.UserId == userId);

        if (issue is null)
            throw new NotFoundException($"Issue with ID {id} does not exist or access denied");

        return issue;
    }


    private async Task<double> ResolveOrderAsync(
        Issue issue, IssueStatus targetStatus, int? beforeId, int? afterId)
    {
        if (beforeId is not null && afterId is not null)
            throw new BadRequestException("Specify either beforeId or afterId, not both");

        var anchorId = beforeId ?? afterId;

        if (anchorId == issue.Id)
            throw new BadRequestException("An issue cannot be positioned relative to itself");

        var column = await LoadColumnAsync(issue.BoardId, targetStatus, issue.Id);

        int index;

        if (anchorId is null)
        {
            index = column.Count;
        }
        else
        {
            var anchor = await context.Issues
                .FirstOrDefaultAsync(i => i.Id == anchorId && i.BoardId == issue.BoardId);

            if (anchor is null)
                throw new NotFoundException($"Issue with ID {anchorId} does not exist");

            if (anchor.Status != targetStatus)
                throw new BadRequestException($"Issue with ID {anchorId} is not in the target column");

            index = column.FindIndex(i => i.Id == anchorId);

            if (afterId is not null)
                index++;
        }

        var (left, right) = Neighbours(column, index);
        var order = Between(left, right);

        if (!FitsBetween(order, left, right))
        {
            Renumber(column);
            (left, right) = Neighbours(column, index);
            order = Between(left, right);
        }

        return order;
    }

    private Task<List<Issue>> LoadColumnAsync(int boardId, IssueStatus status, int excludeIssueId)
        => context.Issues
            .Where(i => i.BoardId == boardId && i.Status == status && i.Id != excludeIssueId)
            .OrderBy(i => i.Order)
            .ThenBy(i => i.Id)
            .ToListAsync();

    private static (double? Left, double? Right) Neighbours(List<Issue> column, int index)
    {
        var left = index > 0 ? column[index - 1].Order : (double?)null;
        var right = index < column.Count ? column[index].Order : (double?)null;

        return (left, right);
    }

    private static double Between(double? left, double? right) => (left, right) switch
    {
        (null, null) => OrderGap,
        (null, { } rightOrder) => rightOrder - OrderGap,
        ({ } leftOrder, null) => leftOrder + OrderGap,
        ({ } leftOrder, { } rightOrder) => (leftOrder + rightOrder) / 2.0
    };

    private static bool FitsBetween(double order, double? left, double? right)
        => (left is null || order > left) && (right is null || order < right);

    private static void Renumber(List<Issue> column)
    {
        for (var i = 0; i < column.Count; i++)
            column[i].Order = (i + 1) * OrderGap;
    }
}
