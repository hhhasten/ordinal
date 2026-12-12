using System.ComponentModel.DataAnnotations;

namespace TaskTrackerApp.Api.DTOs;

public record CreateBoardRequest(
    [property: Required, StringLength(100, MinimumLength = 1)] string Title);