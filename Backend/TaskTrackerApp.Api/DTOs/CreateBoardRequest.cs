using System.ComponentModel.DataAnnotations;

namespace TaskTrackerApp.Api.DTOs;

public record CreateBoardRequest(
    [Required, StringLength(100, MinimumLength = 1)] string Title);