using Auth0rize.Application.DTOs.Responses;
using Auth0rize.Application.Interfaces;
using Auth0rize.Domain.ValueObjects;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Auth0rize.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public sealed class AuditController : ControllerBase
{
    private readonly IAuditQueryService _auditQueryService;
    private readonly ILogger<AuditController> _logger;

    public AuditController(IAuditQueryService auditQueryService, ILogger<AuditController> logger)
    {
        _auditQueryService = auditQueryService;
        _logger = logger;
    }

    [HttpGet("authentication")]
    [Authorize(Policy = "audit.read")]
    [ProducesResponseType(typeof(ApiResponse<PagedResponse<AuditEventResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAuthenticationEvents(
        [FromQuery] long? userId = null,
        [FromQuery] long? applicationId = null,
        [FromQuery] long? domainId = null,
        [FromQuery] string? source = null,
        [FromQuery] string? eventType = null,
        [FromQuery] bool? success = null,
        [FromQuery] string? search = null,
        [FromQuery] bool onlySessions = false,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] PaginationParams? pagination = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _auditQueryService.GetAuthenticationEventsAsync(
            userId, applicationId, domainId, source, eventType, success, search, onlySessions,
            startDate, endDate, pagination, cancellationToken);
        return Ok(ApiResponse<PagedResponse<AuditEventResponse>>.Ok(result));
    }

    [HttpGet("authentication/{id:long}")]
    [Authorize(Policy = "audit.read")]
    [ProducesResponseType(typeof(ApiResponse<AuditEventResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAuthenticationEvent(long id, CancellationToken cancellationToken)
    {
        var result = await _auditQueryService.GetAuthenticationEventAsync(id, cancellationToken);
        if (result is null)
        {
            return NotFound(ApiResponse.Fail("El registro de autenticación no existe."));
        }

        return Ok(ApiResponse<AuditEventResponse>.Ok(result));
    }

    [HttpGet("authentication/dashboard")]
    [Authorize(Policy = "audit.read")]
    [ProducesResponseType(typeof(ApiResponse<DashboardActivityStatsResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDashboardStats(CancellationToken cancellationToken)
    {
        var result = await _auditQueryService.GetDashboardStatsAsync(cancellationToken);
        return Ok(ApiResponse<DashboardActivityStatsResponse>.Ok(result));
    }

    [HttpGet("administrative")]
    [Authorize(Policy = "audit.read")]
    [ProducesResponseType(typeof(ApiResponse<PagedResponse<AdministrativeEventResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAdministrativeEvents(
        [FromQuery] long? userId = null,
        [FromQuery] long? targetUserId = null,
        [FromQuery] long? domainId = null,
        [FromQuery] long? companyId = null,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] PaginationParams? pagination = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _auditQueryService.GetAdministrativeEventsAsync(
            userId, targetUserId, domainId, companyId, startDate, endDate, pagination, cancellationToken);
        return Ok(ApiResponse<PagedResponse<AdministrativeEventResponse>>.Ok(result));
    }
}
