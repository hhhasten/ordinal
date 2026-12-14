using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ordinal.Api.DTOs;
using Ordinal.Api.Extensions;
using Ordinal.Api.Services;

namespace Ordinal.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class BoardsController(IBoardService service) : ControllerBase
{
    /// <summary>
    /// Creating new Kanban Board, also creates one example task
    /// </summary>
    /// <param name="request">Create board request DTO</param>
    /// <returns>Board with specified ID</returns>
    [HttpPost]
    [ProducesResponseType(typeof(BoardResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateAsync(CreateBoardRequest request)
    {
        var userId = User.GetId();
        
        var board = await service.CreateAsync(request, userId);
        return CreatedAtRoute("GetBoardById", new {id = board.Id}, board);
    }

    /// <summary>
    /// Get all Kanban Boards from database
    /// </summary>
    /// <returns>All boards data</returns>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<BoardResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllAsync() 
        => Ok(await service.GetAllAsync(User.GetId()));

    /// <summary>
    /// Get the Kanban Board from database by its ID
    /// </summary>
    /// <param name="id">ID of the board to get</param>
    /// <returns>Board data</returns>
    [HttpGet("{id:int}", Name = "GetBoardById")]
    [ProducesResponseType(typeof(BoardResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAsync(int id)
        => Ok(await service.GetAsync(id, User.GetId()));

    /// <summary>
    /// Deletes the Kanban Board from database by its ID
    /// </summary>
    /// <param name="id">ID of the board to delete</param>
    /// <returns>A success message</returns>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteAsync(int id)
    {
        await service.DeleteAsync(id, User.GetId());
        return NoContent();
    }

    /// <summary>
    /// Updates the whole board
    /// </summary>
    /// <param name="id">ID of the board to update</param>
    /// <param name="request">New Board request</param>
    /// <returns></returns>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(BoardResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateAsync(int id, [FromBody] UpdateBoardRequest request)
    {
        if (id != request.Id)
            return BadRequest("ID in the URL does not match the ID in the request body.");

        return Ok(await service.UpdateAsync(request, User.GetId()));
    }
}