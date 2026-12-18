using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using Ordinal.Api.DTOs;
using Ordinal.Api.Entities;
using Ordinal.Api.Exceptions;
using Ordinal.Api.Services;

namespace Ordinal.IntegrationTests;

public class AuthServiceIntegrationTests
{
    [Fact]
    public async Task RegisterAsync_WithEmailInDifferentCase_ThrowsConflict()
    {
        await using var context = await TestDatabase.CreateContextAsync();
        var service = new AuthService(context, NullLogger<IAuthService>.Instance, TestDatabase.JwtOptions());

        var unique = Guid.NewGuid().ToString("N");
        var email = $"person{unique}@example.com";

        await service.RegisterAsync(new RegisterRequest(email, $"user{unique}", "Password123"));

        await Assert.ThrowsAsync<ConflictException>(() => service.RegisterAsync(
            new RegisterRequest(email.ToUpperInvariant(), $"other{unique}", "Password123")));

        Assert.Equal(1, await context.Users.CountAsync(u => u.Email == email));
    }

    [Fact]
    public async Task UniqueIndex_RejectsDuplicateEmailIgnoringCase()
    {
        await using var context = await TestDatabase.CreateContextAsync();

        var unique = Guid.NewGuid().ToString("N");
        var email = $"dup{unique}@example.com";

        context.Users.Add(new User
        {
            Email = email,
            Username = $"first{unique}",
            PasswordHash = "hash",
            CreatedAt = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        context.Users.Add(new User
        {
            Email = email.ToUpperInvariant(),
            Username = $"second{unique}",
            PasswordHash = "hash",
            CreatedAt = DateTime.UtcNow
        });

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
        var postgres = Assert.IsType<PostgresException>(exception.InnerException);

        Assert.Equal(PostgresErrorCodes.UniqueViolation, postgres.SqlState);
        Assert.Equal("IX_Users_Email", postgres.ConstraintName);
    }
}
