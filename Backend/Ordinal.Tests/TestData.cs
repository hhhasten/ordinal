using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Ordinal.Api.Configuration;
using Ordinal.Api.Data;
using Ordinal.Api.Entities;
using Ordinal.Api.Enums;

namespace Ordinal.Tests;

internal static class TestData
{
    public const string Password = "Password123";

    public static async Task<AppDbContext> CreateContextAsync()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        return context;
    }

    public static IOptions<JwtSettings> JwtOptions() => Options.Create(new JwtSettings
    {
        SecretKey = new string('x', 32),
        Issuer = "test-issuer",
        Audience = "test-audience",
        ExpiryMinutes = 60
    });

    public static User NewUser(
        int id = 1,
        string email = "user@example.com",
        string username = "user") => new()
        {
            Id = id,
            Email = email,
            Username = username,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(Password),
            CreatedAt = DateTime.UtcNow
        };

    public static Board NewBoard(
        int id = 10,
        int userId = 1,
        string title = "Board") => new()
        {
            Id = id,
            Title = title,
            UserId = userId
        };

    public static Issue NewIssue(
        int id = 100,
        int boardId = 10,
        string title = "Issue",
        IssueStatus status = IssueStatus.ToDo,
        double order = 1000) => new()
        {
            Id = id,
            Title = title,
            BoardId = boardId,
            Status = status,
            Order = order
        };
}
