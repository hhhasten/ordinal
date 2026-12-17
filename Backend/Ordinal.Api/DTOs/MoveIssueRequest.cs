using System.ComponentModel.DataAnnotations;
using Ordinal.Api.Enums;

namespace Ordinal.Api.DTOs;

public record MoveIssueRequest(
    [Required, EnumDataType(typeof(IssueStatus))] IssueStatus? NewStatus,
    [Range(1, int.MaxValue)] int? BeforeId,
    [Range(1, int.MaxValue)] int? AfterId);
