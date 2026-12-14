using Microsoft.AspNetCore.Mvc;
using Ordinal.Api.DTOs;
using Ordinal.Api.Services;

namespace Ordinal.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(IAuthService service) : ControllerBase
{
    /// <summary>
    /// User registration
    /// </summary>
    /// <param name="request">Register request</param>
    /// <returns>ID of the created user</returns>
    [HttpPost("register")]
    [ProducesResponseType(typeof(object), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RegisterAsync(RegisterRequest request)
    {
        var createdUser = await service.RegisterAsync(request);
        return StatusCode(201, new { id = createdUser });
    }

    /// <summary>
    /// User login
    /// </summary>
    /// <param name="request">Login request</param>
    /// <returns>JWT</returns>
    [HttpPost("login")]
    [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> LoginAsync(LoginRequest request)
        => Ok(await service.LoginAsync(request));
}
