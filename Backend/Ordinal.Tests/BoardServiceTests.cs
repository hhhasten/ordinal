using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Ordinal.Api.Data;
using Ordinal.Api.DTOs;
using Ordinal.Api.Exceptions;
using Ordinal.Api.Services;

namespace Ordinal.Tests;

public class BoardServiceTests
{
    private static BoardService CreateService(AppDbContext context)
        => new(context, NullLogger<BoardService>.Instance);

    [Fact]
    public async Task CreateAsync_WithExistingUser_CreatesBoardForThatUser()
    {
        await using var context = await TestData.CreateContextAsync();
        context.Users.Add(TestData.NewUser(id: 1));
        await context.SaveChangesAsync();

        var service = CreateService(context);

        var board = await service.CreateAsync(new CreateBoardRequest("Roadmap"), userId: 1);

        Assert.True(board.Id > 0);
        Assert.Equal("Roadmap", board.Title);
        Assert.Equal(1, board.UserId);
        Assert.Equal(1, await context.Boards.CountAsync());
    }

    [Fact]
    public async Task CreateAsync_WithMissingUser_ThrowsNotFound()
    {
        await using var context = await TestData.CreateContextAsync();
        var service = CreateService(context);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.CreateAsync(new CreateBoardRequest("Roadmap"), userId: 999));
    }

    [Fact]
    public async Task GetAllAsync_ReturnsOnlyOwnBoards()
    {
        await using var context = await TestData.CreateContextAsync();
        context.Users.Add(TestData.NewUser(id: 1, email: "me@example.com", username: "me"));
        context.Users.Add(TestData.NewUser(id: 2, email: "other@example.com", username: "other"));
        context.Boards.Add(TestData.NewBoard(id: 10, userId: 1, title: "My Board"));
        context.Boards.Add(TestData.NewBoard(id: 20, userId: 2, title: "Alien Board"));
        await context.SaveChangesAsync();

        var service = CreateService(context);

        var boards = await service.GetAllAsync(userId: 1);

        var board = Assert.Single(boards);
        Assert.Equal("My Board", board.Title);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsIssuesOrderedByPosition()
    {
        await using var context = await TestData.CreateContextAsync();
        context.Users.Add(TestData.NewUser(id: 1));
        context.Boards.Add(TestData.NewBoard(id: 10, userId: 1));
        context.Issues.Add(TestData.NewIssue(id: 101, boardId: 10, title: "Third", order: 3000));
        context.Issues.Add(TestData.NewIssue(id: 102, boardId: 10, title: "First", order: 1000));
        context.Issues.Add(TestData.NewIssue(id: 103, boardId: 10, title: "Second", order: 2000));
        await context.SaveChangesAsync();

        var service = CreateService(context);

        var boards = await service.GetAllAsync(userId: 1);

        Assert.Equal(
            new[] { "First", "Second", "Third" },
            boards[0].Issues.Select(i => i.Title));
    }

    [Fact]
    public async Task GetAsync_ForAnotherUsersBoard_ThrowsNotFound()
    {
        await using var context = await TestData.CreateContextAsync();
        context.Users.Add(TestData.NewUser(id: 2, email: "other@example.com", username: "other"));
        context.Boards.Add(TestData.NewBoard(id: 20, userId: 2));
        await context.SaveChangesAsync();

        var service = CreateService(context);

        await Assert.ThrowsAsync<NotFoundException>(() => service.GetAsync(id: 20, userId: 1));
    }

    [Fact]
    public async Task UpdateAsync_ForAnotherUsersBoard_ThrowsNotFound()
    {
        await using var context = await TestData.CreateContextAsync();
        context.Users.Add(TestData.NewUser(id: 2, email: "other@example.com", username: "other"));
        context.Boards.Add(TestData.NewBoard(id: 20, userId: 2));
        await context.SaveChangesAsync();

        var service = CreateService(context);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.UpdateAsync(new UpdateBoardRequest(20, "Hijacked", string.Empty), userId: 1));
    }

    [Fact]
    public async Task DeleteAsync_RemovesBoard()
    {
        await using var context = await TestData.CreateContextAsync();
        context.Users.Add(TestData.NewUser(id: 1));
        context.Boards.Add(TestData.NewBoard(id: 10, userId: 1));
        await context.SaveChangesAsync();

        var service = CreateService(context);

        await service.DeleteAsync(id: 10, userId: 1);

        Assert.Empty(context.Boards);
    }

    [Fact]
    public async Task DeleteAsync_ForAnotherUsersBoard_ThrowsNotFound()
    {
        await using var context = await TestData.CreateContextAsync();
        context.Users.Add(TestData.NewUser(id: 2, email: "other@example.com", username: "other"));
        context.Boards.Add(TestData.NewBoard(id: 20, userId: 2));
        await context.SaveChangesAsync();

        var service = CreateService(context);

        await Assert.ThrowsAsync<NotFoundException>(() => service.DeleteAsync(id: 20, userId: 1));
        Assert.Equal(1, await context.Boards.CountAsync());
    }

    [Fact]
    public async Task UpdateAsync_ChangesTitleAndDescription()
    {
        await using var context = await TestData.CreateContextAsync();
        context.Users.Add(TestData.NewUser(id: 1));
        context.Boards.Add(TestData.NewBoard(id: 10, userId: 1, title: "Old"));
        await context.SaveChangesAsync();

        var service = CreateService(context);

        var board = await service.UpdateAsync(new UpdateBoardRequest(10, "New", "Updated"), userId: 1);

        Assert.Equal("New", board.Title);
        Assert.Equal("Updated", board.Description);
    }
}
