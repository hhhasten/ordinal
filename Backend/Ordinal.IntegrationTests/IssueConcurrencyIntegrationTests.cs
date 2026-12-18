using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Ordinal.Api.Data;
using Ordinal.Api.DTOs;
using Ordinal.Api.Entities;
using Ordinal.Api.Enums;
using Ordinal.Api.Exceptions;
using Ordinal.Api.Services;

namespace Ordinal.IntegrationTests;

public class IssueConcurrencyIntegrationTests
{
    [Fact]
    public async Task MoveAsync_WithStaleVersion_ThrowsPreconditionFailed()
    {
        var (userId, issueId, version) = await SeedIssueAsync();

        await using (var first = await TestDatabase.CreateContextAsync())
        {
            var moved = await CreateService(first).MoveAsync(
                issueId, new MoveIssueRequest(IssueStatus.InProgress, null, null), userId, version);

            Assert.Equal("InProgress", moved.Status);
            Assert.NotEqual(version, moved.Version);
        }

        await using (var second = await TestDatabase.CreateContextAsync())
        {
            await Assert.ThrowsAsync<PreconditionFailedException>(() => CreateService(second).MoveAsync(
                issueId, new MoveIssueRequest(IssueStatus.Done, null, null), userId, version));
        }

        await using var verify = await TestDatabase.CreateContextAsync();
        var issue = await verify.Issues.SingleAsync(i => i.Id == issueId);
        Assert.Equal(IssueStatus.InProgress, issue.Status);
    }

    [Fact]
    public async Task MoveAsync_WithCurrentVersion_Succeeds()
    {
        var (userId, issueId, version) = await SeedIssueAsync();

        await using var context = await TestDatabase.CreateContextAsync();
        var moved = await CreateService(context).MoveAsync(
            issueId, new MoveIssueRequest(IssueStatus.Done, null, null), userId, version);

        Assert.Equal("Done", moved.Status);
        Assert.NotEqual(version, moved.Version);
    }

    [Fact]
    public async Task UpdateAsync_WithStaleVersion_ThrowsPreconditionFailed()
    {
        var (userId, issueId, version) = await SeedIssueAsync();

        await using (var first = await TestDatabase.CreateContextAsync())
        {
            await CreateService(first).UpdateAsync(issueId, new UpdateIssueRequest("First writer", ""), userId, version);
        }

        await using (var second = await TestDatabase.CreateContextAsync())
        {
            await Assert.ThrowsAsync<PreconditionFailedException>(() => CreateService(second).UpdateAsync(
                issueId, new UpdateIssueRequest("Second writer", ""), userId, version));
        }

        await using var verify = await TestDatabase.CreateContextAsync();
        var issue = await verify.Issues.SingleAsync(i => i.Id == issueId);
        Assert.Equal("First writer", issue.Title);
    }

    [Fact]
    public async Task MoveAsync_WithoutExpectedVersion_SkipsTheCheck()
    {
        var (userId, issueId, _) = await SeedIssueAsync();

        await using (var first = await TestDatabase.CreateContextAsync())
        {
            await CreateService(first).MoveAsync(
                issueId, new MoveIssueRequest(IssueStatus.InProgress, null, null), userId);
        }

        await using var second = await TestDatabase.CreateContextAsync();
        var moved = await CreateService(second).MoveAsync(
            issueId, new MoveIssueRequest(IssueStatus.Done, null, null), userId);

        Assert.Equal("Done", moved.Status);
    }

    private static IssueService CreateService(AppDbContext context)
        => new(context, NullLogger<IssueService>.Instance);

    private static async Task<(int UserId, int IssueId, uint Version)> SeedIssueAsync()
    {
        await using var context = await TestDatabase.CreateContextAsync();

        var unique = Guid.NewGuid().ToString("N");

        var user = new User
        {
            Email = $"concurrency{unique}@example.com",
            Username = $"concurrency{unique}",
            PasswordHash = "hash",
            CreatedAt = DateTime.UtcNow
        };

        context.Users.Add(user);
        await context.SaveChangesAsync();

        var board = new Board
        {
            Title = "Concurrency",
            Description = string.Empty,
            UserId = user.Id
        };

        context.Boards.Add(board);
        await context.SaveChangesAsync();

        var issue = new Issue
        {
            Title = "Card",
            Description = string.Empty,
            BoardId = board.Id,
            Status = IssueStatus.ToDo,
            Order = 1000
        };

        context.Issues.Add(issue);
        await context.SaveChangesAsync();

        Assert.NotEqual(0u, issue.Version);

        return (user.Id, issue.Id, issue.Version);
    }
}
