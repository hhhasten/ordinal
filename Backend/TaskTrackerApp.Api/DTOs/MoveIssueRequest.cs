using System.ComponentModel.DataAnnotations;
using TaskTrackerApp.Api.Enums;

namespace TaskTrackerApp.Api.DTOs;

public record MoveIssueRequest(
    [EnumDataType(typeof(IssueStatus))] IssueStatus NewStatus,
    [Range(0, double.MaxValue)] double? PrevOrder,
    [Range(0, double.MaxValue)] double? NextOrder);