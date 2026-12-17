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

    private static async Task AddIssueAsync(
        AppDbContext context, int id, IssueStatus status, double order, int boardId = 10)
    {
        context.Issues.Add(TestData.NewIssue(id: id, boardId: boardId, status: status, order: order));
        await context.SaveChangesAsync();
    }

    private static async Task<double[]> ColumnOrdersAsync(AppDbContext context, IssueStatus status)
        => await context.Issues
            .Where(i => i.Status == status)
            .OrderBy(i => i.Order)
            .ThenBy(i => i.Id)
            .Select(i => i.Order)
            .ToArrayAsync();

    [Fact]
    public async Task CreateAsync_AppendsToEndOfItsOwnColumn()
    {
        await using var context = await TestData.CreateContextAsync();
        await SeedBoardAsync(context);
        await AddIssueAsync(context, 101, IssueStatus.ToDo, order: 5000);
        await AddIssueAsync(context, 102, IssueStatus.InProgress, order: 100000);

        var service = CreateService(context);

        var created = await service.CreateAsync(
            new CreateIssueRequest("New", null, BoardId: 10, IssueStatus.ToDo), userId: 1);

        Assert.Equal(6000, created.Order);
    }

    [Fact]
    public async Task CreateAsync_InEmptyColumn_StartsAtGap()
    {
        await using var context = await TestData.CreateContextAsync();
        await SeedBoardAsync(context);
        await AddIssueAsync(context, 101, IssueStatus.ToDo, order: 5000);

        var service = CreateService(context);

        var created = await service.CreateAsync(
            new CreateIssueRequest("New", null, BoardId: 10, IssueStatus.Done), userId: 1);

        Assert.Equal(1000, created.Order);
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
        await AddIssueAsync(context, 100, IssueStatus.ToDo, order: 1000);

        var service = CreateService(context);

        var issue = await service.GetAsync(100, userId: 1);

        Assert.Equal(1000, issue.Order);
    }

    [Fact]
    public async Task GetAsync_ForAnotherUsersIssue_ThrowsNotFound()
    {
        await using var context = await TestData.CreateContextAsync();
        await SeedBoardAsync(context, userId: 2, boardId: 20);
        await AddIssueAsync(context, 100, IssueStatus.ToDo, order: 1000, boardId: 20);

        var service = CreateService(context);

        await Assert.ThrowsAsync<NotFoundException>(() => service.GetAsync(100, userId: 1));
    }

    [Fact]
    public async Task GetByBoardIdAsync_OrdersByPositionThenId()
    {
        await using var context = await TestData.CreateContextAsync();
        await SeedBoardAsync(context);
        await AddIssueAsync(context, 101, IssueStatus.ToDo, order: 2000);
        await AddIssueAsync(context, 102, IssueStatus.ToDo, order: 1000);
        await AddIssueAsync(context, 103, IssueStatus.ToDo, order: 2000);

        var service = CreateService(context);

        var issues = await service.GetByBoardIdAsync(boardId: 10, userId: 1);

        Assert.Equal(new[] { 102, 101, 103 }, issues.Select(i => i.Id));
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
        await AddIssueAsync(context, 100, IssueStatus.InProgress, order: 2500);

        var service = CreateService(context);

        var updated = await service.UpdateAsync(100, new UpdateIssueRequest("Renamed", "New text"), userId: 1);

        Assert.Equal("Renamed", updated.Title);
        Assert.Equal("InProgress", updated.Status);
        Assert.Equal(2500, updated.Order);
    }

    [Fact]
    public async Task UpdateAsync_ForAnotherUsersIssue_ThrowsNotFound()
    {
        await using var context = await TestData.CreateContextAsync();
        await SeedBoardAsync(context, userId: 2, boardId: 20);
        await AddIssueAsync(context, 100, IssueStatus.ToDo, order: 1000, boardId: 20);

        var service = CreateService(context);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.UpdateAsync(100, new UpdateIssueRequest("Hijacked", string.Empty), userId: 1));
    }

    [Fact]
    public async Task MoveAsync_IntoEmptyColumn_StartsAtGap()
    {
        await using var context = await TestData.CreateContextAsync();
        await SeedBoardAsync(context);
        await AddIssueAsync(context, 100, IssueStatus.ToDo, order: 4000);

        var service = CreateService(context);

        var moved = await service.MoveAsync(
            100, new MoveIssueRequest(IssueStatus.InProgress, null, null), userId: 1);

        Assert.Equal(1000, moved.Order);
        Assert.Equal("InProgress", moved.Status);
    }

    [Fact]
    public async Task MoveAsync_WithNoAnchors_AppendsToEndOfColumn()
    {
        await using var context = await TestData.CreateContextAsync();
        await SeedBoardAsync(context);
        await AddIssueAsync(context, 101, IssueStatus.InProgress, order: 1000);
        await AddIssueAsync(context, 102, IssueStatus.InProgress, order: 2000);
        await AddIssueAsync(context, 100, IssueStatus.ToDo, order: 1000);

        var service = CreateService(context);

        var moved = await service.MoveAsync(
            100, new MoveIssueRequest(IssueStatus.InProgress, null, null), userId: 1);

        Assert.Equal(3000, moved.Order);
    }

    [Fact]
    public async Task MoveAsync_BeforeFirst_PlacesBeforeIt()
    {
        await using var context = await TestData.CreateContextAsync();
        await SeedBoardAsync(context);
        await AddIssueAsync(context, 101, IssueStatus.InProgress, order: 2000);
        await AddIssueAsync(context, 100, IssueStatus.ToDo, order: 1000);

        var service = CreateService(context);

        var moved = await service.MoveAsync(
            100, new MoveIssueRequest(IssueStatus.InProgress, BeforeId: 101, null), userId: 1);

        Assert.Equal(1000, moved.Order);
        Assert.Equal(new[] { 1000.0, 2000.0 }, await ColumnOrdersAsync(context, IssueStatus.InProgress));
    }

    [Fact]
    public async Task MoveAsync_BetweenNeighbours_PlacesInTheMiddle()
    {
        await using var context = await TestData.CreateContextAsync();
        await SeedBoardAsync(context);
        await AddIssueAsync(context, 101, IssueStatus.InProgress, order: 1000);
        await AddIssueAsync(context, 102, IssueStatus.InProgress, order: 2000);
        await AddIssueAsync(context, 100, IssueStatus.ToDo, order: 1000);

        var service = CreateService(context);

        var moved = await service.MoveAsync(
            100, new MoveIssueRequest(IssueStatus.InProgress, BeforeId: 102, null), userId: 1);

        Assert.Equal(1500, moved.Order);
        Assert.Equal(new[] { 1000.0, 1500.0, 2000.0 }, await ColumnOrdersAsync(context, IssueStatus.InProgress));
    }

    [Fact]
    public async Task MoveAsync_AfterAnAnchor_PlacesAfterIt()
    {
        await using var context = await TestData.CreateContextAsync();
        await SeedBoardAsync(context);
        await AddIssueAsync(context, 101, IssueStatus.ToDo, order: 1000);
        await AddIssueAsync(context, 102, IssueStatus.ToDo, order: 2000);
        await AddIssueAsync(context, 100, IssueStatus.ToDo, order: 3000);

        var service = CreateService(context);

        var moved = await service.MoveAsync(
            100, new MoveIssueRequest(IssueStatus.ToDo, null, AfterId: 101), userId: 1);

        Assert.Equal(1500, moved.Order);
        Assert.Equal(new[] { 101, 100, 102 }, (await service.GetByBoardIdAsync(10, 1)).Select(i => i.Id));
    }

    [Fact]
    public async Task MoveAsync_WithinSameColumn_ReordersAndKeepsOthers()
    {
        await using var context = await TestData.CreateContextAsync();
        await SeedBoardAsync(context);
        await AddIssueAsync(context, 101, IssueStatus.ToDo, order: 1000);
        await AddIssueAsync(context, 102, IssueStatus.ToDo, order: 2000);
        await AddIssueAsync(context, 103, IssueStatus.ToDo, order: 3000);

        var service = CreateService(context);

        await service.MoveAsync(103, new MoveIssueRequest(IssueStatus.ToDo, null, AfterId: 101), userId: 1);

        var issues = await service.GetByBoardIdAsync(10, 1);
        Assert.Equal(new[] { 101, 103, 102 }, issues.Select(i => i.Id));
        Assert.Equal(new[] { 1000.0, 1500.0, 2000.0 }, issues.Select(i => i.Order));
    }

    [Fact]
    public async Task MoveAsync_RenumbersColumn_WhenNeighboursAreTooClose()
    {
        await using var context = await TestData.CreateContextAsync();
        await SeedBoardAsync(context);
        await AddIssueAsync(context, 101, IssueStatus.InProgress, order: 1000);
        await AddIssueAsync(context, 102, IssueStatus.InProgress, order: Math.BitIncrement(1000.0));
        await AddIssueAsync(context, 100, IssueStatus.ToDo, order: 1000);

        var service = CreateService(context);

        var moved = await service.MoveAsync(
            100, new MoveIssueRequest(IssueStatus.InProgress, BeforeId: 102, null), userId: 1);

        Assert.Equal(1500, moved.Order);
        Assert.Equal(new[] { 1000.0, 1500.0, 2000.0 }, await ColumnOrdersAsync(context, IssueStatus.InProgress));
    }

    [Fact]
    public async Task MoveAsync_WithNullStatus_ThrowsBadRequest()
    {
        await using var context = await TestData.CreateContextAsync();
        await SeedBoardAsync(context);
        await AddIssueAsync(context, 100, IssueStatus.ToDo, order: 1000);

        var service = CreateService(context);

        await Assert.ThrowsAsync<BadRequestException>(() =>
            service.MoveAsync(100, new MoveIssueRequest(null, null, null), userId: 1));
    }

    [Fact]
    public async Task MoveAsync_WithBothAnchors_ThrowsBadRequest()
    {
        await using var context = await TestData.CreateContextAsync();
        await SeedBoardAsync(context);
        await AddIssueAsync(context, 101, IssueStatus.ToDo, order: 1000);
        await AddIssueAsync(context, 102, IssueStatus.ToDo, order: 2000);
        await AddIssueAsync(context, 100, IssueStatus.ToDo, order: 3000);

        var service = CreateService(context);

        await Assert.ThrowsAsync<BadRequestException>(() =>
            service.MoveAsync(100, new MoveIssueRequest(IssueStatus.ToDo, 101, 102), userId: 1));
    }

    [Fact]
    public async Task MoveAsync_WithAnchorInAnotherColumn_ThrowsBadRequest()
    {
        await using var context = await TestData.CreateContextAsync();
        await SeedBoardAsync(context);
        await AddIssueAsync(context, 101, IssueStatus.ToDo, order: 1000);
        await AddIssueAsync(context, 100, IssueStatus.ToDo, order: 2000);

        var service = CreateService(context);

        await Assert.ThrowsAsync<BadRequestException>(() =>
            service.MoveAsync(100, new MoveIssueRequest(IssueStatus.InProgress, null, AfterId: 101), userId: 1));
    }

    [Fact]
    public async Task MoveAsync_WithMissingAnchor_ThrowsNotFound()
    {
        await using var context = await TestData.CreateContextAsync();
        await SeedBoardAsync(context);
        await AddIssueAsync(context, 100, IssueStatus.ToDo, order: 1000);

        var service = CreateService(context);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.MoveAsync(100, new MoveIssueRequest(IssueStatus.ToDo, null, AfterId: 999_999), userId: 1));
    }

    [Fact]
    public async Task MoveAsync_RelativeToItself_ThrowsBadRequest()
    {
        await using var context = await TestData.CreateContextAsync();
        await SeedBoardAsync(context);
        await AddIssueAsync(context, 100, IssueStatus.ToDo, order: 1000);

        var service = CreateService(context);

        await Assert.ThrowsAsync<BadRequestException>(() =>
            service.MoveAsync(100, new MoveIssueRequest(IssueStatus.ToDo, null, AfterId: 100), userId: 1));
    }

    [Fact]
    public async Task MoveAsync_ForAnotherUsersIssue_ThrowsNotFound()
    {
        await using var context = await TestData.CreateContextAsync();
        await SeedBoardAsync(context, userId: 2, boardId: 20);
        await AddIssueAsync(context, 100, IssueStatus.ToDo, order: 1000, boardId: 20);

        var service = CreateService(context);

        await Assert.ThrowsAsync<NotFoundException>(() => service.MoveAsync(
            100, new MoveIssueRequest(IssueStatus.Done, null, null), userId: 1));
    }

    [Fact]
    public async Task DeleteAsync_RemovesIssue()
    {
        await using var context = await TestData.CreateContextAsync();
        await SeedBoardAsync(context);
        await AddIssueAsync(context, 100, IssueStatus.ToDo, order: 1000);

        var service = CreateService(context);

        await service.DeleteAsync(100, userId: 1);

        Assert.Empty(context.Issues);
    }

    [Fact]
    public async Task DeleteAsync_ForAnotherUsersIssue_ThrowsNotFound()
    {
        await using var context = await TestData.CreateContextAsync();
        await SeedBoardAsync(context, userId: 2, boardId: 20);
        await AddIssueAsync(context, 100, IssueStatus.ToDo, order: 1000, boardId: 20);

        var service = CreateService(context);

        await Assert.ThrowsAsync<NotFoundException>(() => service.DeleteAsync(100, userId: 1));
        Assert.Single(context.Issues);
    }
}
