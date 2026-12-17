using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Ordinal.Api.Data;
using Ordinal.Api.DTOs;
using Ordinal.Api.Enums;
using Ordinal.Api.Exceptions;
using Ordinal.Api.Services;

namespace Ordinal.Tests;

public class IssueServiceTests
{
    private static IssueService CreateService(AppDbContext context)
        => new(context, NullLogger<IssueService>.Instance);

    private static async Task SeedBoardAsync(AppDbContext context, int userId = 1, int boardId = 10)
    {
        context.Users.Add(TestData.NewUser(id: userId, email: $"user{userId}@example.com", username: $"user{userId}"));
        context.Boards.Add(TestData.NewBoard(id: boardId, userId: userId));
        await context.SaveChangesAsync();
    }

    [Fact]
    public async Task CreateAsync_AppendsAfterTheHighestPosition()
    {
        await using var context = await TestData.CreateContextAsync();
        await SeedBoardAsync(context);
        context.Issues.Add(TestData.NewIssue(id: 101, boardId: 10, order: 1000));
        context.Issues.Add(TestData.NewIssue(id: 102, boardId: 10, order: 2000));
        await context.SaveChangesAsync();

        var service = CreateService(context);

        var created = await service.CreateAsync(
            new CreateIssueRequest("New", null, BoardId: 10, IssueStatus.ToDo), userId: 1);

        Assert.Equal(3000, created.Order);
        Assert.Equal("ToDo", created.Status);
        Assert.Equal(string.Empty, created.Description);
    }

    [Fact]
    public async Task CreateAsync_OnAnotherUsersBoard_ThrowsNotFound()
    {
        await using var context = await TestData.CreateContextAsync();
        await SeedBoardAsync(context, userId: 2, boardId: 20);

        var service = CreateService(context);

        await Assert.ThrowsAsync<NotFoundException>(() => service.CreateAsync(
            new CreateIssueRequest("New", null, BoardId: 20, IssueStatus.ToDo), userId: 1));
    }

    [Fact]
    public async Task GetAsync_ReturnsIssueOfOwnBoard()
    {
        await using var context = await TestData.CreateContextAsync();
        await SeedBoardAsync(context);
        context.Issues.Add(TestData.NewIssue(id: 100, boardId: 10, title: "Readme"));
        await context.SaveChangesAsync();

        var service = CreateService(context);

        var issue = await service.GetAsync(100, userId: 1);

        Assert.Equal("Readme", issue.Title);
    }

    [Fact]
    public async Task GetAsync_ForAnotherUsersIssue_ThrowsNotFound()
    {
        await using var context = await TestData.CreateContextAsync();
        await SeedBoardAsync(context, userId: 2, boardId: 20);
        context.Issues.Add(TestData.NewIssue(id: 100, boardId: 20));
        await context.SaveChangesAsync();

        var service = CreateService(context);

        await Assert.ThrowsAsync<NotFoundException>(() => service.GetAsync(100, userId: 1));
    }

    [Fact]
    public async Task GetByBoardIdAsync_ReturnsIssuesOrderedByPosition()
    {
        await using var context = await TestData.CreateContextAsync();
        await SeedBoardAsync(context);
        context.Issues.Add(TestData.NewIssue(id: 101, boardId: 10, title: "Second", order: 2000));
        context.Issues.Add(TestData.NewIssue(id: 102, boardId: 10, title: "First", order: 1000));
        await context.SaveChangesAsync();

        var service = CreateService(context);

        var issues = await service.GetByBoardIdAsync(boardId: 10, userId: 1);

        Assert.Equal(new[] { "First", "Second" }, issues.Select(i => i.Title));
    }

    [Fact]
    public async Task GetByBoardIdAsync_ForAnotherUsersBoard_ThrowsNotFound()
    {
        await using var context = await TestData.CreateContextAsync();
        await SeedBoardAsync(context, userId: 2, boardId: 20);

        var service = CreateService(context);

        await Assert.ThrowsAsync<NotFoundException>(() => service.GetByBoardIdAsync(boardId: 20, userId: 1));
    }

    [Fact]
    public async Task UpdateAsync_DoesNotChangeStatusOrPosition()
    {
        await using var context = await TestData.CreateContextAsync();
        await SeedBoardAsync(context);
        context.Issues.Add(TestData.NewIssue(
            id: 100, boardId: 10, status: IssueStatus.InProgress, order: 2500));
        await context.SaveChangesAsync();

        var service = CreateService(context);

        var updated = await service.UpdateAsync(100, new UpdateIssueRequest("Renamed", "New text"), userId: 1);

        Assert.Equal("Renamed", updated.Title);
        Assert.Equal("InProgress", updated.Status);
        Assert.Equal(2500, updated.Order);
        Assert.Equal(IssueStatus.InProgress, (await context.Issues.SingleAsync()).Status);
    }

    [Fact]
    public async Task UpdateAsync_ForAnotherUsersIssue_ThrowsNotFound()
    {
        await using var context = await TestData.CreateContextAsync();
        await SeedBoardAsync(context, userId: 2, boardId: 20);
        context.Issues.Add(TestData.NewIssue(id: 100, boardId: 20));
        await context.SaveChangesAsync();

        var service = CreateService(context);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.UpdateAsync(100, new UpdateIssueRequest("Hijacked", string.Empty), userId: 1));
    }

    [Theory]
    [InlineData(null, 500.0, 250.0)]
    [InlineData(100.0, null, 1100.0)]
    [InlineData(null, null, 1000.0)]
    [InlineData(100.0, 200.0, 150.0)]
    public async Task MoveAsync_ComputesPositionBetweenNeighbours(
        double? prevOrder, double? nextOrder, double expectedOrder)
    {
        await using var context = await TestData.CreateContextAsync();
        await SeedBoardAsync(context);
        context.Issues.Add(TestData.NewIssue(id: 100, boardId: 10));
        await context.SaveChangesAsync();

        var service = CreateService(context);

        var moved = await service.MoveAsync(
            100,
            new MoveIssueRequest(IssueStatus.InProgress, prevOrder, nextOrder),
            userId: 1);

        Assert.Equal(expectedOrder, moved.Order);
        Assert.Equal("InProgress", moved.Status);
        Assert.Equal(expectedOrder, (await context.Issues.SingleAsync()).Order);
    }

    [Fact]
    public async Task MoveAsync_ForAnotherUsersIssue_ThrowsNotFound()
    {
        await using var context = await TestData.CreateContextAsync();
        await SeedBoardAsync(context, userId: 2, boardId: 20);
        context.Issues.Add(TestData.NewIssue(id: 100, boardId: 20));
        await context.SaveChangesAsync();

        var service = CreateService(context);

        await Assert.ThrowsAsync<NotFoundException>(() => service.MoveAsync(
            100, new MoveIssueRequest(IssueStatus.Done, null, null), userId: 1));
    }

    [Fact]
    public async Task DeleteAsync_RemovesIssue()
    {
        await using var context = await TestData.CreateContextAsync();
        await SeedBoardAsync(context);
        context.Issues.Add(TestData.NewIssue(id: 100, boardId: 10));
        await context.SaveChangesAsync();

        var service = CreateService(context);

        await service.DeleteAsync(100, userId: 1);

        Assert.Empty(context.Issues);
    }

    [Fact]
    public async Task DeleteAsync_ForAnotherUsersIssue_ThrowsNotFound()
    {
        await using var context = await TestData.CreateContextAsync();
        await SeedBoardAsync(context, userId: 2, boardId: 20);
        context.Issues.Add(TestData.NewIssue(id: 100, boardId: 20));
        await context.SaveChangesAsync();

        var service = CreateService(context);

        await Assert.ThrowsAsync<NotFoundException>(() => service.DeleteAsync(100, userId: 1));
        Assert.Single(context.Issues);
    }
}
