namespace Ordinal.Api.Entities;

public class User
{
    public int Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    
    public string PasswordHash { get; set; } = string.Empty;
    
    public List<Board> Boards { get; set; } = [];
}