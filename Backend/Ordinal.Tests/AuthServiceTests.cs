using System.IdentityModel.Tokens.Jwt;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Ordinal.Api.Data;
using Ordinal.Api.DTOs;
using Ordinal.Api.Exceptions;
using Ordinal.Api.Services;

namespace Ordinal.Tests;

public class AuthServiceTests
{
    private static AuthService CreateService(AppDbContext context)
        => new(context, NullLogger<IAuthService>.Instance, TestData.JwtOptions());

    [Fact]
    public async Task RegisterAsync_WithValidRequest_TrimsInputAndHashesPassword()
    {
        await using var context = await TestData.CreateContextAsync();
        var service = CreateService(context);

        var id = await service.RegisterAsync(
            new RegisterRequest("  User@Example.com  ", "  tester  ", "Password123"));

        var user = await context.Users.SingleAsync(u => u.Id == id);
        Assert.Equal("User@Example.com", user.Email);
        Assert.Equal("tester", user.Username);
        Assert.NotEqual("Password123", user.PasswordHash);
        Assert.True(BCrypt.Net.BCrypt.Verify("Password123", user.PasswordHash));
        Assert.NotEqual(default, user.CreatedAt);
    }

    [Fact]
    public async Task RegisterAsync_WithExistingEmail_ThrowsConflict()
    {
        await using var context = await TestData.CreateContextAsync();
        context.Users.Add(TestData.NewUser(email: "taken@example.com"));
        await context.SaveChangesAsync();

        var service = CreateService(context);

        await Assert.ThrowsAsync<ConflictException>(() => service.RegisterAsync(
            new RegisterRequest("taken@example.com", "another", "Password123")));
    }

    [Fact]
    public async Task RegisterAsync_WithExistingUsername_ThrowsConflict()
    {
        await using var context = await TestData.CreateContextAsync();
        context.Users.Add(TestData.NewUser(username: "taken"));
        await context.SaveChangesAsync();

        var service = CreateService(context);

        await Assert.ThrowsAsync<ConflictException>(() => service.RegisterAsync(
            new RegisterRequest("another@example.com", "taken", "Password123")));
    }

    [Theory]
    [InlineData("123")]
    [InlineData("test@")]
    [InlineData("test@.com")]
    [InlineData("@domain.com")]
    [InlineData("just string with spaces")]
    public async Task RegisterAsync_WithInvalidEmail_ThrowsBadRequest(string invalidEmail)
    {
        await using var context = await TestData.CreateContextAsync();
        var service = CreateService(context);

        await Assert.ThrowsAsync<BadRequestException>(() => service.RegisterAsync(
            new RegisterRequest(invalidEmail, "tester", "Password123")));
    }

    [Fact]
    public async Task LoginAsync_WithValidCredentials_ReturnsSignedTokenWithClaims()
    {
        await using var context = await TestData.CreateContextAsync();
        var user = TestData.NewUser(email: "user@example.com", username: "tester");
        context.Users.Add(user);
        await context.SaveChangesAsync();

        var service = CreateService(context);

        var response = await service.LoginAsync(new LoginRequest("  user@example.com ", "Password123"));

        Assert.False(string.IsNullOrWhiteSpace(response.Token));
        Assert.Equal(user.Id, response.User.Id);
        Assert.Equal("tester", response.User.Username);

        var token = new JwtSecurityTokenHandler().ReadJwtToken(response.Token);
        Assert.Equal("test-issuer", token.Issuer);
        Assert.Contains("test-audience", token.Audiences);
        Assert.Contains(token.Claims, c => c.Type == JwtRegisteredClaimNames.Sub && c.Value == user.Id.ToString());
        Assert.Contains(token.Claims, c => c.Type == "username" && c.Value == "tester");
        Assert.True(token.ValidTo > DateTime.UtcNow);
    }

    [Fact]
    public async Task LoginAsync_WithWrongPassword_ThrowsUnauthorized()
    {
        await using var context = await TestData.CreateContextAsync();
        context.Users.Add(TestData.NewUser(email: "user@example.com"));
        await context.SaveChangesAsync();

        var service = CreateService(context);

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            service.LoginAsync(new LoginRequest("user@example.com", "WrongPassword")));
    }

    [Fact]
    public async Task LoginAsync_WithUnknownEmail_ThrowsUnauthorized()
    {
        await using var context = await TestData.CreateContextAsync();
        var service = CreateService(context);

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            service.LoginAsync(new LoginRequest("nobody@example.com", "Password123")));
    }
}
