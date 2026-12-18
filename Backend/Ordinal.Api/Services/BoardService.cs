using Microsoft.EntityFrameworkCore;
using Ordinal.Api.Exceptions;
using Ordinal.Api.Data;
using Ordinal.Api.DTOs;
using Ordinal.Api.Entities;
using Ordinal.Api.Enums;

namespace Ordinal.Api.Services;

public partial class BoardService(AppDbContext context, ILogger<BoardService> logger) : IBoardService
{
    public async Task<BoardResponse> CreateAsync(CreateBoardRequest request, int userId)
    {
        var creator = await context.Users.FindAsync(userId);
        if (creator is null)
            throw new NotFoundException($"User with id {userId} does not exist");

        var board = new Board
        {
            Title = request.Title,
            UserId = userId,
            User = creator
        };

        context.Boards.Add(board);
        await context.SaveChangesAsync();
        LogBoardCreated(board.Id, board.Title, board.UserId);

        return MapBoardResponse(board);
    }

    public async Task<List<BoardResponse>> GetAllAsync(int userId)
        => await context.Boards
            .Where(b => b.UserId == userId)
            .Select(b => new BoardResponse(
                b.Id,
                b.Title,
                b.Description,
                b.User != null ? b.User.Username : "Guest",
                b.UserId,
                b.Issues
                    .OrderBy(i => i.Order)
                    .ThenBy(i => i.Id)
                    .Select(i => new IssueResponse(i.Id, i.Title, i.Description, i.Status.ToString(), i.Order, i.Version))
                    .ToList()
            )).ToListAsync();

    public async Task<BoardResponse> GetAsync(int id, int userId) =>
        MapBoardResponse(await GetBoardAndCheckAccessAsync(id, userId));

    public async Task DeleteAsync(int id, int userId)
    {
        var board = await context.Boards.FirstOrDefaultAsync(b => b.Id == id && b.UserId == userId);

        if (board is null)
            throw new NotFoundException($"Board with id {id} does not exist or access denied");

        context.Boards.Remove(board);
        await context.SaveChangesAsync();
        LogBoardDeleted(board.Id, board.Title, board.UserId);
    }

    public async Task<BoardResponse> UpdateAsync(UpdateBoardRequest request, int userId)
    {
        var board = await GetBoardAndCheckAccessAsync(request.Id, userId);

        var oldTitle = board.Title;
        board.Title = request.Title;
        board.Description = request.Description;

        await context.SaveChangesAsync();
        LogBoardUpdated(board.Id, oldTitle, board.UserId);

        return MapBoardResponse(board);
    }

    [LoggerMessage(
        Level = LogLevel.Debug,
        Message = "Board {boardId} \"{oldBoardTitle}\" was updated by user {creatorId}")]
    public partial void LogBoardUpdated(int boardId, string oldBoardTitle, int creatorId);

    [LoggerMessage(
        Level = LogLevel.Debug,
        Message = "Board {boardId} \"{boardTitle}\" was created by user {creatorId}")]
    public partial void LogBoardCreated(int boardId, string boardTitle, int creatorId);

    [LoggerMessage(
        Level = LogLevel.Debug,
        Message = "Board {boardId} \"{boardTitle}\" was deleted by user {creatorId}")]
    public partial void LogBoardDeleted(int boardId, string boardTitle, int creatorId);


    static BoardResponse MapBoardResponse(Board board)
        => new BoardResponse(
            board.Id,
            board.Title,
            board.Description,
            board.User != null ? board.User.Username : "Guest",
            board.UserId,
            board.Issues.Select(i => new IssueResponse(
                i.Id,
                i.Title,
                i.Description,
                i.Status.ToString(),
                i.Order,
                i.Version))
                .OrderBy(i => i.Order)
                .ThenBy(i => i.Id)
                .ToList());

    private async Task<Board> GetBoardAndCheckAccessAsync(int id, int userId)
    {
        var board = await context.Boards
            .Include(b => b.User)
            .Include(b => b.Issues)
            .FirstOrDefaultAsync(b => b.Id == id && b.UserId == userId);

        if (board is null)
            throw new NotFoundException($"Board with id {id} does not exist or access denied");

        return board;
    }
}
