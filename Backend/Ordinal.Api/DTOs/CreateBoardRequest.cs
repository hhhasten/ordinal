using System.ComponentModel.DataAnnotations;

namespace Ordinal.Api.DTOs;

public record CreateBoardRequest(
    [Required, StringLength(100, MinimumLength = 1)] string Title);
