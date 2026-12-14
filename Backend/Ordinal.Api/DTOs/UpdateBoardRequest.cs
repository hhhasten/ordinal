using System.ComponentModel.DataAnnotations;

namespace Ordinal.Api.DTOs;

public record UpdateBoardRequest(
    [Range(1, int.MaxValue)] int Id, 
    [Required, StringLength(100, MinimumLength = 1)] string Title, 
    [StringLength(200)] string Description);