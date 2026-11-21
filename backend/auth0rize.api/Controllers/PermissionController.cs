using Auth0rize.Application.DTOs.Responses;
using Auth0rize.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Auth0rize.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public sealed class PermissionController : ControllerBase
{
    private readonly ILogger<PermissionController> _logger;

    public PermissionController(ILogger<PermissionController> logger)
    {
        _logger = logger;
    }

    [HttpGet]
    [Authorize(Policy = "permissions.read")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public IActionResult GetPermissions(CancellationToken cancellationToken)
    {
        return Ok(ApiResponse.Ok("Permissions endpoint"));
    }

    [HttpGet("{id:int}")]
    [Authorize(Policy = "permissions.read")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public IActionResult GetPermission(short id, CancellationToken cancellationToken)
    {
        return Ok(ApiResponse.Ok($"Permission {id}"));
    }
}
