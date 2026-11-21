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
public sealed class DomainController : ControllerBase
{
    private readonly IDomainService _domainService;
    private readonly ILogger<DomainController> _logger;

    public DomainController(IDomainService domainService, ILogger<DomainController> logger)
    {
        _domainService = domainService;
        _logger = logger;
    }

    [HttpGet]
    [Authorize(Policy = "domains.read")]
    [ProducesResponseType(typeof(ApiResponse<PagedResponse<DomainResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDomains([FromQuery] PaginationParams pagination, CancellationToken cancellationToken)
    {
        var result = await _domainService.GetPagedAsync(pagination, cancellationToken);
        return Ok(ApiResponse<PagedResponse<DomainResponse>>.Ok(result));
    }

    [HttpGet("{id:long}")]
    [Authorize(Policy = "domains.read")]
    [ProducesResponseType(typeof(ApiResponse<DomainResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDomain(long id, CancellationToken cancellationToken)
    {
        var result = await _domainService.GetByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<DomainResponse>.Ok(result));
    }

    [HttpPost]
    [Authorize(Policy = "domains.create")]
    [ProducesResponseType(typeof(ApiResponse<DomainResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateDomain([FromBody] CreateDomainRequest request, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        var result = await _domainService.CreateAsync(request, userId, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<DomainResponse>.Ok(result));
    }

    [HttpPut("{id:long}")]
    [Authorize(Policy = "domains.update")]
    [ProducesResponseType(typeof(ApiResponse<DomainResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateDomain(long id, [FromBody] UpdateDomainRequest request, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        var result = await _domainService.UpdateAsync(id, request, userId, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), cancellationToken);
        return Ok(ApiResponse<DomainResponse>.Ok(result));
    }

    [HttpDelete("{id:long}")]
    [Authorize(Policy = "domains.delete")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteDomain(long id, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        await _domainService.DeleteAsync(id, userId, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), cancellationToken);
        return Ok(ApiResponse.Ok("Domain deleted."));
    }

    [HttpGet("{id:long}/users")]
    [Authorize(Policy = "domains.read")]
    [ProducesResponseType(typeof(ApiResponse<PagedResponse<object>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDomainUsers(long id, [FromQuery] PaginationParams pagination, CancellationToken cancellationToken)
    {
        var result = await _domainService.GetUsersAsync(id, pagination, cancellationToken);
        return Ok(ApiResponse<PagedResponse<object>>.Ok(result));
    }

    [HttpPost("{id:long}/users/{userId:long}")]
    [Authorize(Policy = "domains.update")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> AssignUser(long id, long userId, CancellationToken cancellationToken)
    {
        var performedBy = long.Parse(User.FindFirst("sub")!.Value);
        var request = new AssignDomainRequest { UserId = userId, DomainId = id, RoleId = 2 };
        await _domainService.AssignUserAsync(request, performedBy, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), cancellationToken);
        return Ok(ApiResponse.Ok("User assigned to domain."));
    }

    [HttpDelete("{id:long}/users/{userId:long}")]
    [Authorize(Policy = "domains.update")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> RemoveUser(long id, long userId, CancellationToken cancellationToken)
    {
        var performedBy = long.Parse(User.FindFirst("sub")!.Value);
        await _domainService.RemoveUserAsync(userId, id, performedBy, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), cancellationToken);
        return Ok(ApiResponse.Ok("User removed from domain."));
    }
}
