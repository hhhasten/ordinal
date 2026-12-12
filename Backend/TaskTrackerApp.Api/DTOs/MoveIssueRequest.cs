using System.ComponentModel.DataAnnotations;
using TaskTrackerApp.Api.Enums;

namespace TaskTrackerApp.Api.DTOs;

public record MoveIssueRequest(
    [property: EnumDataType(typeof(IssueStatus))] IssueStatus NewStatus,
    [property: Range(0, double.MaxValue)] double? PrevOrder,
    [property: Range(0, double.MaxValue)] double? NextOrder);