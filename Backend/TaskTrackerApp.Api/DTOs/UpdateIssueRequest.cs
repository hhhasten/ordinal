using System.ComponentModel.DataAnnotations;
using TaskTrackerApp.Api.Enums;

namespace TaskTrackerApp.Api.DTOs;

public record UpdateIssueRequest(
    [Required] [MaxLength(100)] string Title,
    [MaxLength(500)] string Description
    );