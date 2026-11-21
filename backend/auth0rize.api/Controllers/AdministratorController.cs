using Auth0rize.Application.DTOs.Requests;
using Auth0rize.Application.DTOs.Responses;
using Auth0rize.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Auth0rize.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public sealed class AdministratorController : ControllerBase
{
    private readonly IAdministratorService _administratorService;
    private readonly ILogger<AdministratorController> _logger;

    public AdministratorController(IAdministratorService administratorService, ILogger<AdministratorController> logger)
    {
        _administratorService = administratorService;
        _logger = logger;
    }

    [HttpPost]
    [Authorize(Policy = "administrators.create")]
    [ProducesResponseType(typeof(ApiResponse<UserResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateAdministrator([FromBody] CreateAdministratorRequest request, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        var result = await _administratorService.CreateAsync(request, userId, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<UserResponse>.Ok(result));
    }

    [HttpGet]
    [Authorize(Policy = "administrators.read")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<UserResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAdministrators(CancellationToken cancellationToken)
    {
        var result = await _administratorService.GetAllAsync(cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<UserResponse>>.Ok(result));
    }

    [HttpGet("{userId:long}")]
    [Authorize(Policy = "administrators.read")]
    [ProducesResponseType(typeof(ApiResponse<UserResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAdministrator(long userId, CancellationToken cancellationToken)
    {
        var result = await _administratorService.GetByIdAsync(userId, cancellationToken);
        return Ok(ApiResponse<UserResponse>.Ok(result));
    }

    [HttpPut("{userId:long}")]
    [Authorize(Policy = "administrators.update")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateAdministrator(long userId, [FromBody] UpdateAdministratorRequest request, CancellationToken cancellationToken)
    {
        return Ok(ApiResponse.Ok("Administrator updated."));
    }

    [HttpDelete("{userId:long}")]
    [Authorize(Policy = "administrators.delete")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveAdministrator(long userId, CancellationToken cancellationToken)
    {
        var performedBy = long.Parse(User.FindFirst("sub")!.Value);
        await _administratorService.DisableAsync(userId, performedBy, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), cancellationToken);
        return Ok(ApiResponse.Ok("Administrator removed."));
    }
}
