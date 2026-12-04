using Auth0rize.Application.DTOs.Requests;
using Auth0rize.Application.DTOs.Responses;
using Auth0rize.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Auth0rize.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public sealed class SsoController : ControllerBase
{
    private readonly ISsoService _ssoService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<SsoController> _logger;

    public SsoController(ISsoService ssoService, IConfiguration configuration, ILogger<SsoController> logger)
    {
        _ssoService = ssoService;
        _configuration = configuration;
        _logger = logger;
    }

    /// <summary>
    /// Devuelve la URL base del portal de login SSO (sitio estático Angular)
    /// que las aplicaciones integradas consumen. Se configura vía Sso:PortalBaseUrl.
    /// </summary>
    [HttpGet("portal-url")]
    [Authorize(Policy = "sso.read")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public IActionResult GetPortalUrl()
    {
        var portalBaseUrl = (_configuration["Sso:PortalBaseUrl"]
            ?? _configuration["Frontend:BaseUrl"]
            ?? "http://localhost:4200").TrimEnd('/');
        return Ok(ApiResponse.Ok(null, new { portalBaseUrl }));
    }

    [HttpGet("pages/{id:long}")]
    [Authorize(Policy = "sso.read")]
    [ProducesResponseType(typeof(ApiResponse<SsoPageResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPage(long id, CancellationToken cancellationToken)
    {
        var result = await _ssoService.GetPageByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<SsoPageResponse>.Ok(result));
    }

    [HttpGet("pages/domain/{domainId:long}")]
    [Authorize(Policy = "sso.read")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<SsoPageResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPagesByDomain(long domainId, CancellationToken cancellationToken)
    {
        var result = await _ssoService.GetPagesByDomainIdAsync(domainId, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<SsoPageResponse>>.Ok(result));
    }

    [HttpPost("pages")]
    [Authorize(Policy = "sso.update")]
    [ProducesResponseType(typeof(ApiResponse<SsoPageResponse>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreatePage([FromBody] CreateSsoPageRequest request, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        var result = await _ssoService.CreatePageAsync(request, userId, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<SsoPageResponse>.Ok(result));
    }

    [HttpPut("pages/{id:long}")]
    [Authorize(Policy = "sso.update")]
    [ProducesResponseType(typeof(ApiResponse<SsoPageResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdatePage(long id, [FromBody] UpdateSsoPageRequest request, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        var result = await _ssoService.UpdatePageAsync(id, request, userId, cancellationToken);
        return Ok(ApiResponse<SsoPageResponse>.Ok(result));
    }

    [HttpDelete("pages/{id:long}")]
    [Authorize(Policy = "sso.update")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeletePage(long id, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        await _ssoService.DeletePageAsync(id, userId, cancellationToken);
        return Ok(ApiResponse.Ok("Page deleted."));
    }

    [HttpGet("templates")]
    [Authorize(Policy = "sso.read")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTemplates([FromQuery] long ssoPageId, CancellationToken cancellationToken)
    {
        var result = await _ssoService.GetTemplatesByPageIdAsync(ssoPageId, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<SsoTemplateResponse>>.Ok(result));
    }

    [HttpGet("templates/{id:long}")]
    [Authorize(Policy = "sso.read")]
    [ProducesResponseType(typeof(ApiResponse<SsoTemplateResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetTemplate(long id, CancellationToken cancellationToken)
    {
        var result = await _ssoService.GetTemplateByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<SsoTemplateResponse>.Ok(result));
    }

    [HttpPost("templates")]
    [Authorize(Policy = "sso.update")]
    [ProducesResponseType(typeof(ApiResponse<SsoTemplateResponse>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateTemplate([FromBody] CreateSsoTemplateRequest request, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        var result = await _ssoService.CreateTemplateAsync(request, userId, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<SsoTemplateResponse>.Ok(result));
    }

    [HttpPut("templates/{id:long}")]
    [Authorize(Policy = "sso.update")]
    [ProducesResponseType(typeof(ApiResponse<SsoTemplateResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateTemplate(long id, [FromBody] UpdateSsoTemplateRequest request, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        var result = await _ssoService.UpdateTemplateAsync(id, request, userId, cancellationToken);
        return Ok(ApiResponse<SsoTemplateResponse>.Ok(result));
    }

    [HttpDelete("templates/{id:long}")]
    [Authorize(Policy = "sso.update")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteTemplate(long id, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        await _ssoService.DeleteTemplateAsync(id, userId, cancellationToken);
        return Ok(ApiResponse.Ok("Template deleted."));
    }
}
