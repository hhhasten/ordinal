using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using Ordinal.Api.Data;
using Ordinal.Api.Entities;
using Ordinal.Api.Services;

namespace Ordinal.Tests;

public class BoardServiceTests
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

    [Fact]
    public async Task GetAllAsync_ShouldReturnOnlyUserBoards()
    {
        // --- Arrange ---
        
        var context = await GetDbContextAsync();
        var mockLogger = new Mock<ILogger<BoardService>>(); 
        var service = new BoardService(context, mockLogger.Object);

        int myUserId = 1;
        int someUserId = 2;
        
        context.Users.Add(new User { Id = myUserId, Username = "Me", Email = "1@1.com", PasswordHash = "hash" });
        context.Users.Add(new User { Id = someUserId, Username = "Some user", Email = "2@2.com", PasswordHash = "hash" });
        
        context.Boards.Add(new Board { Id = 10, Title = "My Board", UserId = myUserId });
        context.Boards.Add(new Board { Id = 20, Title = "Alien Board", UserId = someUserId });
        
        await context.SaveChangesAsync();
        
        // --- Act ---
        
        var result = await service.GetAllAsync(myUserId);

        // --- Assert ---
        
        Assert.NotNull(result);
        Assert.Single(result);
        Assert.Equal("My Board", result[0].Title);
    }
}