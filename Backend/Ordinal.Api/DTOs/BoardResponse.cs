namespace Ordinal.Api.DTOs;

public record BoardResponse(
    int Id, 
    string Title, string Description, 
    string Username, int UserId,
    List<IssueResponse> Issues);