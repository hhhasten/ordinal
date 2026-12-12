using System.ComponentModel.DataAnnotations;

namespace TaskTrackerApp.Api.DTOs;

public record RegisterRequest(
    [property: Required, EmailAddress, StringLength(100)] string Email,
    [property: Required, StringLength(50, MinimumLength = 3)] string Username,
    [property: Required, StringLength(100, MinimumLength = 8)] string Password);