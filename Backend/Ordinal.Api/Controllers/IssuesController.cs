using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ordinal.Api.DTOs;
using Ordinal.Api.Extensions;
using Ordinal.Api.Services;

namespace Ordinal.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class IssuesController(IIssueService service) : ControllerBase
{
    /// <summary>
    /// Creates new issue
    /// </summary>
    /// <param name="request">Create issue request DTO</param>
    /// <returns>Created issue</returns>
    [HttpPost]
    [ProducesResponseType(typeof(IssueResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateAsync(CreateIssueRequest request)
    {
        var createdIssue = await service.CreateAsync(request, User.GetId());
        Response.Headers.ETag = createdIssue.Version.ToETag();
        return CreatedAtRoute("GetIssueById", new { id = createdIssue.Id }, createdIssue);
    }

    /// <summary>
    /// Gets issue by specified ID
    /// </summary>
    /// <param name="id">Issue ID</param>
    /// <returns>Issue data</returns>
    [HttpGet("{id:int}", Name = "GetIssueById")]
    [ProducesResponseType(typeof(IssueResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAsync(int id)
    {
        var issue = await service.GetAsync(id, User.GetId());
        Response.Headers.ETag = issue.Version.ToETag();
        return Ok(issue);
    }

    /// <summary>
    /// Gets all issues from specified board ID
    /// </summary>
    /// <param name="boardId">ID of the board</param>
    /// <returns>All issues of the board</returns>
    [HttpGet("/api/boards/{boardId:int}/issues")]
    [ProducesResponseType(typeof(IEnumerable<IssueResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetByBoardIdAsync(int boardId)
        => Ok(await service.GetByBoardIdAsync(boardId, User.GetId()));

    /// <summary>
    /// Deletes Issue by ID
    /// </summary>
    /// <param name="id">Issue ID</param>
    /// <returns>No content response</returns>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteAsync(int id)
    {
        await service.DeleteAsync(id, User.GetId());
        return NoContent();
    }

    /// <summary>
    /// Updates information about Issue
    /// </summary>
    /// <param name="id">Issue ID</param>
    /// <param name="request">Update Issue Request DTO</param>
    /// <param name="ifMatch">Version of the issue the client last saw</param>
    /// <returns>Updated Issue Response</returns>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(IssueResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status412PreconditionFailed)]
    [ProducesResponseType(StatusCodes.Status428PreconditionRequired)]
    public async Task<IActionResult> UpdateAsync(
        int id, UpdateIssueRequest request, [FromHeader(Name = "If-Match")] string? ifMatch)
    {
        var updated = await service.UpdateAsync(id, request, User.GetId(), ifMatch.ParseIfMatch());
        Response.Headers.ETag = updated.Version.ToETag();
        return Ok(updated);
    }

    /// <summary>
    /// Changes issue status (Moves issue to specified column)
    /// </summary>
    /// <param name="id">Issue ID</param>
    /// <param name="request">Move Issue Request DTO</param>
    /// <param name="ifMatch">Version of the issue the client last saw</param>
    /// <returns>Updated Issue Response</returns>
    [HttpPatch("{id:int}/status")]
    [ProducesResponseType(typeof(IssueResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status412PreconditionFailed)]
    [ProducesResponseType(StatusCodes.Status428PreconditionRequired)]
    public async Task<IActionResult> MoveAsync(
        int id, MoveIssueRequest request, [FromHeader(Name = "If-Match")] string? ifMatch)
    {
        var moved = await service.MoveAsync(id, request, User.GetId(), ifMatch.ParseIfMatch());
        Response.Headers.ETag = moved.Version.ToETag();
        return Ok(moved);
    }
}
