using System.ComponentModel.DataAnnotations;

namespace TaskTrackerApp.Api.DTOs;

public record UpdateBoardRequest(
    [property: Range(1, int.MaxValue)] int Id, 
    [property: Required, StringLength(100, MinimumLength = 1)] string Title, 
    [property: StringLength(200)] string Description);