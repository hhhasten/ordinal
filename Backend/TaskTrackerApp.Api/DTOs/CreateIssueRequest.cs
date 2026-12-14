using System.ComponentModel.DataAnnotations;
using TaskTrackerApp.Api.Enums;

namespace TaskTrackerApp.Api.DTOs;

public record CreateIssueRequest(
    [Required, StringLength(150, MinimumLength = 1)] string Title,
    [StringLength(200)] string? Description,
    [Range(1, int.MaxValue)] int BoardId,
    [EnumDataType(typeof(IssueStatus))] IssueStatus Status);