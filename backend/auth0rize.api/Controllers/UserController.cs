using Auth0rize.Application.DTOs.Requests;
using Auth0rize.Application.DTOs.Responses;
using Auth0rize.Application.Interfaces;
using Auth0rize.Domain.ValueObjects;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Auth0rize.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public sealed class UserController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly ILogger<UserController> _logger;

    public UserController(IUserService userService, ILogger<UserController> logger)
    {
        _userService = userService;
        _logger = logger;
    }

    [HttpGet]
    [Authorize(Policy = "users.read")]
    [ProducesResponseType(typeof(ApiResponse<UserListResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUsers([FromQuery] PaginationParams pagination, CancellationToken cancellationToken)
    {
        var viewerId = CurrentUserId;
        var result = await _userService.GetPagedAsync(pagination, viewerId, cancellationToken);
        return Ok(ApiResponse<UserListResponse>.Ok(result));
    }

    [HttpGet("{id:long}")]
    [Authorize(Policy = "users.read")]
    [ProducesResponseType(typeof(ApiResponse<UserResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetUser(long id, CancellationToken cancellationToken)
    {
        var result = await _userService.GetByIdAsync(id, CurrentUserId, cancellationToken);
        return Ok(ApiResponse<UserResponse>.Ok(result));
    }

    [HttpGet("{id:long}/applications")]
    [Authorize(Policy = "users.read")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<UserApplicationResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUserApplications(long id, CancellationToken cancellationToken)
    {
        var result = await _userService.GetApplicationsAsync(id, CurrentUserId, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<UserApplicationResponse>>.Ok(result));
    }

    [HttpPost]
    [Authorize(Policy = "users.create")]
    [ProducesResponseType(typeof(ApiResponse<UserResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest request, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        var result = await _userService.CreateAsync(request, userId, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<UserResponse>.Ok(result));
    }

    [HttpPut("{id:long}")]
    [Authorize(Policy = "users.update")]
    [ProducesResponseType(typeof(ApiResponse<UserResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateUser(long id, [FromBody] UpdateUserRequest request, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        var result = await _userService.UpdateAsync(id, request, userId, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), cancellationToken);
        return Ok(ApiResponse<UserResponse>.Ok(result));
    }

    [HttpPatch("{id:long}/enable")]
    [Authorize(Policy = "users.update")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> EnableUser(long id, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        await _userService.EnableAsync(id, userId, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), cancellationToken);
        return Ok(ApiResponse.Ok("User enabled."));
    }

    [HttpPatch("{id:long}/disable")]
    [Authorize(Policy = "users.update")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> DisableUser(long id, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        await _userService.DisableAsync(id, userId, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), cancellationToken);
        return Ok(ApiResponse.Ok("User disabled."));
    }

    [HttpDelete("{id:long}")]
    [Authorize(Policy = "users.delete")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteUser(long id, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        await _userService.DeleteAsync(id, userId, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), cancellationToken);
        return Ok(ApiResponse.Ok("User deleted."));
    }

    [HttpPost("roles")]
    [Authorize(Policy = "users.update")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> AssignRole([FromBody] AssignRoleRequest request, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        await _userService.AssignRoleAsync(request, userId, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), cancellationToken);
        return Ok(ApiResponse.Ok("Role assigned."));
    }

    [HttpDelete("{id:long}/roles/{roleId:int}")]
    [Authorize(Policy = "users.update")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> RemoveRole(long id, short roleId, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        await _userService.RemoveRoleAsync(id, roleId, userId, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), cancellationToken);
        return Ok(ApiResponse.Ok("Role removed."));
    }

    [HttpPost("domains")]
    [Authorize(Policy = "users.update")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> AssignDomain([FromBody] AssignDomainRequest request, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        await _userService.AssignDomainAsync(request, userId, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), cancellationToken);
        return Ok(ApiResponse.Ok("Domain assigned."));
    }

    [HttpDelete("{id:long}/domains/{domainId:long}")]
    [Authorize(Policy = "users.update")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> RemoveDomain(long id, long domainId, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        await _userService.RemoveDomainAsync(id, domainId, userId, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), cancellationToken);
        return Ok(ApiResponse.Ok("Domain removed."));
    }

    [HttpPost("companies")]
    [Authorize(Policy = "users.update")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> AssignCompany([FromBody] AssignCompanyRequest request, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        await _userService.AssignCompanyAsync(request, userId, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), cancellationToken);
        return Ok(ApiResponse.Ok("Company assigned."));
    }

    [HttpDelete("{id:long}/companies/{companyId:long}")]
    [Authorize(Policy = "users.update")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> RemoveCompany(long id, long companyId, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        await _userService.RemoveCompanyAsync(id, companyId, userId, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), cancellationToken);
        return Ok(ApiResponse.Ok("Company removed."));
    }

    [HttpPost("applications")]
    [Authorize(Policy = "users.update")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> AssignApplication([FromBody] AssignApplicationRequest request, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        await _userService.AssignApplicationAsync(request, userId, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), cancellationToken);
        return Ok(ApiResponse.Ok("Application assigned."));
    }

    [HttpDelete("{id:long}/applications/{applicationId:long}")]
    [Authorize(Policy = "users.update")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> RemoveApplication(long id, long applicationId, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        await _userService.RemoveApplicationAsync(id, applicationId, userId, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), cancellationToken);
        return Ok(ApiResponse.Ok("Application removed."));
    }

    private long CurrentUserId =>
        long.TryParse(User.FindFirst("sub")?.Value ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var id)
            ? id
            : throw new UnauthorizedAccessException("User identifier not found.");
}
