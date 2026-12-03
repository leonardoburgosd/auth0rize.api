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
public sealed class ApplicationController : ControllerBase
{
    private readonly IApplicationService _applicationService;
    private readonly ILogger<ApplicationController> _logger;

    public ApplicationController(IApplicationService applicationService, ILogger<ApplicationController> logger)
    {
        _applicationService = applicationService;
        _logger = logger;
    }

    [HttpGet]
    [Authorize(Policy = "applications.read")]
    [ProducesResponseType(typeof(ApiResponse<PagedResponse<ApplicationResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetApplications([FromQuery] PaginationParams pagination, CancellationToken cancellationToken)
    {
        var result = await _applicationService.GetPagedAsync(pagination, CurrentUserId, cancellationToken);
        return Ok(ApiResponse<PagedResponse<ApplicationResponse>>.Ok(result));
    }

    [HttpGet("{id:long}")]
    [Authorize(Policy = "applications.read")]
    [ProducesResponseType(typeof(ApiResponse<ApplicationResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetApplication(long id, CancellationToken cancellationToken)
    {
        var result = await _applicationService.GetByIdAsync(id, CurrentUserId, cancellationToken);
        return Ok(ApiResponse<ApplicationResponse>.Ok(result));
    }

    [HttpPost]
    [Authorize(Policy = "applications.create")]
    [ProducesResponseType(typeof(ApiResponse<ApplicationResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateApplication([FromBody] CreateApplicationRequest request, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        var result = await _applicationService.CreateAsync(request, userId, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<ApplicationResponse>.Ok(result));
    }

    [HttpPut("{id:long}")]
    [Authorize(Policy = "applications.update")]
    [ProducesResponseType(typeof(ApiResponse<ApplicationResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateApplication(long id, [FromBody] UpdateApplicationRequest request, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        var result = await _applicationService.UpdateAsync(id, request, userId, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), cancellationToken);
        return Ok(ApiResponse<ApplicationResponse>.Ok(result));
    }

    [HttpDelete("{id:long}")]
    [Authorize(Policy = "applications.delete")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteApplication(long id, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        await _applicationService.DeleteAsync(id, userId, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), cancellationToken);
        return Ok(ApiResponse.Ok("Application deleted."));
    }

    [HttpGet("{id:long}/redirect-uris")]
    [Authorize(Policy = "applications.read")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<RedirectUriResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRedirectUris(long id, CancellationToken cancellationToken)
    {
        var result = await _applicationService.GetRedirectUrisAsync(id, CurrentUserId, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<RedirectUriResponse>>.Ok(result));
    }

    [HttpPost("{id:long}/redirect-uris")]
    [Authorize(Policy = "applications.update")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status201Created)]
    public async Task<IActionResult> AddRedirectUri(long id, [FromBody] CreateRedirectUriRequest request, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        var result = await _applicationService.AddRedirectUriAsync(request, userId, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<object>.Ok(result));
    }

    [HttpDelete("{id:long}/redirect-uris/{uriId:long}")]
    [Authorize(Policy = "applications.update")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> RemoveRedirectUri(long id, long uriId, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        await _applicationService.RemoveRedirectUriAsync(uriId, id, userId, cancellationToken);
        return Ok(ApiResponse.Ok("Redirect URI removed."));
    }

    [HttpGet("{id:long}/scopes")]
    [Authorize(Policy = "applications.read")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetScopes(long id, CancellationToken cancellationToken)
    {
        return Ok(ApiResponse.Ok("Scopes endpoint"));
    }

    [HttpPost("{id:long}/scopes")]
    [Authorize(Policy = "applications.update")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> AddScope(long id, [FromBody] CreateScopeRequest request, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        var result = await _applicationService.AddScopeAsync(id, request.ScopeId, userId, cancellationToken);
        return Ok(ApiResponse<object>.Ok(result));
    }

    [HttpDelete("{id:long}/scopes/{scopeId:int}")]
    [Authorize(Policy = "applications.update")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> RemoveScope(long id, short scopeId, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        await _applicationService.RemoveScopeAsync(id, scopeId, userId, cancellationToken);
        return Ok(ApiResponse.Ok("Scope removed."));
    }

    [HttpGet("{id:long}/domains")]
    [Authorize(Policy = "applications.read")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDomains(long id, CancellationToken cancellationToken)
    {
        return Ok(ApiResponse.Ok("Domains endpoint"));
    }

    [HttpPost("{id:long}/domains")]
    [Authorize(Policy = "applications.update")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> AddDomain(long id, [FromBody] long domainId, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        await _applicationService.AssignDomainAsync(id, domainId, userId, cancellationToken);
        return Ok(ApiResponse.Ok("Domain added."));
    }

    [HttpDelete("{id:long}/domains/{domainId:long}")]
    [Authorize(Policy = "applications.update")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> RemoveDomain(long id, long domainId, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        await _applicationService.RemoveDomainAsync(id, domainId, userId, cancellationToken);
        return Ok(ApiResponse.Ok("Domain removed."));
    }

    [HttpGet("{id:long}/companies")]
    [Authorize(Policy = "applications.read")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCompanies(long id, CancellationToken cancellationToken)
    {
        return Ok(ApiResponse.Ok("Companies endpoint"));
    }

    [HttpPost("{id:long}/companies")]
    [Authorize(Policy = "applications.update")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> AddCompany(long id, [FromBody] long companyId, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        await _applicationService.AssignCompanyAsync(id, companyId, userId, cancellationToken);
        return Ok(ApiResponse.Ok("Company added."));
    }

    [HttpDelete("{id:long}/companies/{companyId:long}")]
    [Authorize(Policy = "applications.update")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> RemoveCompany(long id, long companyId, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        await _applicationService.RemoveCompanyAsync(id, companyId, userId, cancellationToken);
        return Ok(ApiResponse.Ok("Company removed."));
    }

    private long CurrentUserId =>
        long.TryParse(User.FindFirst("sub")?.Value ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var id)
            ? id
            : throw new UnauthorizedAccessException("User identifier not found.");
}
