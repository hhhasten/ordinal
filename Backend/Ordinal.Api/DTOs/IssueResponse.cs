namespace Ordinal.Api.DTOs;

public record IssueResponse(
    int Id,
    string Title,
    string Description,
    string Status,
    double Order,
    uint Version);
