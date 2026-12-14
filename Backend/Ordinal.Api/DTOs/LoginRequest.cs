using System.ComponentModel.DataAnnotations;

namespace Ordinal.Api.DTOs;

public record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password);
