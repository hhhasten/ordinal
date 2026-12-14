using Ordinal.Api.Enums;

namespace Ordinal.Api.Entities;

public class Issue
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    
    public IssueStatus Status { get; set; }
    
    public double Order { get; set; }
    
    public int BoardId { get; set; }
    public Board? Board { get; set; }
}