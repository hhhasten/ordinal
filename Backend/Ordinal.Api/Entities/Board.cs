namespace Ordinal.Api.Entities;

public class Board
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public List<Issue> Issues { get; set; } = [];
    
    public int UserId { get; set; }
    public User? User { get; set; }
}