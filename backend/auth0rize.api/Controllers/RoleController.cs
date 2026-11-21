using Auth0rize.Application.DTOs.Requests;
using Auth0rize.Application.DTOs.Responses;
using Auth0rize.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Auth0rize.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public sealed class RoleController : ControllerBase
{
    private readonly IRoleService _roleService;
    private readonly ILogger<RoleController> _logger;

    public RoleController(IRoleService roleService, ILogger<RoleController> logger)
    {
        _roleService = roleService;
        _logger = logger;
    }

    [HttpGet]
    [Authorize(Policy = "roles.read")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<RoleResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRoles(CancellationToken cancellationToken)
    {
        var result = await _roleService.GetAllAsync(cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<RoleResponse>>.Ok(result));
    }

    [HttpGet("{id:int}")]
    [Authorize(Policy = "roles.read")]
    [ProducesResponseType(typeof(ApiResponse<RoleResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetRole(short id, CancellationToken cancellationToken)
    {
        var result = await _roleService.GetByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<RoleResponse>.Ok(result));
    }

    [HttpPost]
    [Authorize(Policy = "roles.create")]
    [ProducesResponseType(typeof(ApiResponse<RoleResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateRole([FromBody] CreateRoleRequest request, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        var result = await _roleService.CreateAsync(request, userId, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<RoleResponse>.Ok(result));
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = "roles.update")]
    [ProducesResponseType(typeof(ApiResponse<RoleResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateRole(short id, [FromBody] UpdateRoleRequest request, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        var result = await _roleService.UpdateAsync(id, request, userId, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), cancellationToken);
        return Ok(ApiResponse<RoleResponse>.Ok(result));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = "roles.delete")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteRole(short id, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        await _roleService.DeleteAsync(id, userId, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), cancellationToken);
        return Ok(ApiResponse.Ok("Role deleted."));
    }

    [HttpGet("{id:int}/permissions")]
    [Authorize(Policy = "roles.read")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRolePermissions(short id, CancellationToken cancellationToken)
    {
        var role = await _roleService.GetByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<object>.Ok(role));
    }

    [HttpPut("{id:int}/permissions")]
    [Authorize(Policy = "roles.update")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateRolePermissions(short id, [FromBody] UpdateRolePermissionsRequest request, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        if (request.PermissionIds is not null)
        {
            foreach (var permissionId in request.PermissionIds)
            {
                await _roleService.AddPermissionAsync(id, permissionId, userId, cancellationToken);
            }
        }
        return Ok(ApiResponse.Ok("Role permissions updated."));
    }
}
