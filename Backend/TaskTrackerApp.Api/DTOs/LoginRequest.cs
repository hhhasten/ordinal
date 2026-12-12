using System.ComponentModel.DataAnnotations;

namespace TaskTrackerApp.Api.DTOs;

public record LoginRequest(
    [property: Required, EmailAddress] string Email,
    [property: Required] string Password);