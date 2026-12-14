using System.ComponentModel.DataAnnotations;

namespace TaskTrackerApp.Api.DTOs;

public record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password);