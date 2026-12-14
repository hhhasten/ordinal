using System.ComponentModel.DataAnnotations;

namespace TaskTrackerApp.Api.DTOs;

public record RegisterRequest(
    [Required, EmailAddress, StringLength(100)] string Email,
    [Required, StringLength(50, MinimumLength = 3)] string Username,
    [Required, StringLength(100, MinimumLength = 8)] string Password);