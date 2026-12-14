using System.ComponentModel.DataAnnotations;

namespace TaskTrackerApp.Api.DTOs;

public record UpdateIssueRequest(
    [Required, StringLength(150, MinimumLength = 1)] string Title,
    [StringLength(200)] string Description);