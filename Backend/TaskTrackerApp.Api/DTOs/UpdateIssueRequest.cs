using System.ComponentModel.DataAnnotations;

namespace TaskTrackerApp.Api.DTOs;

public record UpdateIssueRequest(
    [property: Required, StringLength(150, MinimumLength = 1)] string Title,
    [property: StringLength(200)] string Description);