using System.ComponentModel.DataAnnotations;
using Ordinal.Api.Enums;

namespace Ordinal.Api.DTOs;

public record MoveIssueRequest(
    [EnumDataType(typeof(IssueStatus))] IssueStatus NewStatus,
    [Range(0, double.MaxValue)] double? PrevOrder,
    [Range(0, double.MaxValue)] double? NextOrder);
