using System.ComponentModel.DataAnnotations;
using TaskTrackerApp.Api.Enums;

namespace TaskTrackerApp.Api.DTOs;

public record CreateIssueRequest(
    [property: Required, StringLength(150, MinimumLength = 1)] string Title,
    [property: StringLength(200)] string? Description,
    [property: Range(1, int.MaxValue)] int BoardId,
    [property: EnumDataType(typeof(IssueStatus))] IssueStatus Status);