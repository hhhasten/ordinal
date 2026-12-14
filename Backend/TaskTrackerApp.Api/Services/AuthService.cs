using Npgsql;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using TaskTrackerApp.Api.Data;
using TaskTrackerApp.Api.DTOs;
using TaskTrackerApp.Api.Entities;
using TaskTrackerApp.Api.Exceptions;

namespace TaskTrackerApp.Api.Services;

public partial class AuthService(AppDbContext context, ILogger<IAuthService> logger, IConfiguration configuration) : IAuthService
{
    public async Task<int> RegisterAsync(RegisterRequest request)
    {
        var email = request.Email.Trim();
        var username = request.Username.Trim();
        
        var emailRegex = new Regex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$");
        if (!emailRegex.IsMatch(email))
        {
            throw new BadRequestException("Invalid email format");
        }
        
        if (await context.Users.AnyAsync(u => u.Email == email))
        {
            throw new ConflictException("User with this email already exists");
        }
        if (await context.Users.AnyAsync(u => u.Username == username))
        {
            throw new ConflictException("User with this username already exists");
        }
        
        var user = new User {
            Email = email,
            Username = username,
            CreatedAt = DateTime.UtcNow,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password)
        };

        context.Users.Add(user);
        try
        {
            await context.SaveChangesAsync();
        }
        catch(DbUpdateException ex) 
            when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } pg)
        {
            if (pg.ConstraintName == "IX_Users_Email")
            {
                throw new ConflictException("User with this email already exists");
            }
            if (pg.ConstraintName == "IX_Users_Username")
            {
                throw new ConflictException("User with this username already exists");
            }
            
            throw;
        }
        LogUserRegistered(email, username, user.Id);
        
        return user.Id;
    }
    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        var email = request.Email.Trim();
        var user = await context.Users.FirstOrDefaultAsync(u => u.Email == email);
        
        if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            throw new UnauthorizedException("User with this email does not exist");
        }

        var secretKey = configuration["JwtSettings:SecretKey"];
        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey!));
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        List<Claim> claims = [
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim("username", user.Username)
        ];

        var token = new JwtSecurityToken(
            issuer: configuration["JwtSettings:Issuer"],
            audience: configuration["JwtSettings:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(double.Parse(configuration["JwtSettings:ExpiryMinutes"]!)),
            signingCredentials: credentials);

        var tokenString = new JwtSecurityTokenHandler().WriteToken(token);
        
        return new AuthResponse(
            Token: tokenString,
            User: new UserInfo(user.Id, user.Email, user.Username)
        );
    }
    
    [LoggerMessage(
        Level = LogLevel.Debug,
        Message = "User: {email} {username}, registered with id: {id}")]
    public partial void LogUserRegistered(string email, string username, int id);
}