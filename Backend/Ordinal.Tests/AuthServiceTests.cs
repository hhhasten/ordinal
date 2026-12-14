using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Ordinal.Api.Configuration;
using Ordinal.Api.DTOs;
using Ordinal.Api.Data;
using Ordinal.Api.Exceptions;
using Ordinal.Api.Services;

namespace Ordinal.Tests;

public class AuthServiceTests
{
    private async Task<AppDbContext> GetDbContextAsync()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString()) 
            .Options;

        var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        return context;
    }
    
    [Theory]
    [InlineData("123")]
    [InlineData("test@")]
    [InlineData("test@.com")]
    [InlineData("@domain.com")]
    [InlineData("just string with spaces")]
    public async Task RegisterAsync_WithInvalidEmail_ShouldThrowException(string invalidEmail)
    {
        var context = await GetDbContextAsync();
        var mockAuthService = new Mock<ILogger<IAuthService>>();
        var jwtOptions = Options.Create(new JwtSettings
        {
            SecretKey = new string('x', 32),
            Issuer = "test-issuer",
            Audience = "test-audience",
            ExpiryMinutes = 60
        });
        
        var service = new AuthService(context, mockAuthService.Object, jwtOptions);

        var request = new RegisterRequest(invalidEmail, "TestUser", "Password123");
        
        await Assert.ThrowsAsync<BadRequestException>(() => service.RegisterAsync(request));
    }
}