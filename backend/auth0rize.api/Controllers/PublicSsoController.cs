using Auth0rize.Application.DTOs.Responses;
using Auth0rize.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Auth0rize.Api.Controllers;

/// <summary>
/// Diseño público del SSO. Lo consume el portal de autenticación antes de que el
/// usuario inicie sesión, por eso no requiere token.
/// </summary>
[ApiController]
[Route("api/v1/public/sso")]
public sealed class PublicSsoController : ControllerBase
{
    private readonly IPublicSsoService _ssoService;

    public PublicSsoController(IPublicSsoService ssoService)
    {
        _ssoService = ssoService;
    }

    [HttpGet("config")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<PublicSsoConfigResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetConfig(
        [FromQuery] string? clientId,
        [FromQuery] long? domainId,
        [FromQuery] string? domain,
        CancellationToken cancellationToken)
    {
        var result = await _ssoService.GetConfigAsync(clientId, domainId, domain, cancellationToken);

        // El diseño puede cambiar desde el dashboard en cualquier momento.
        Response.Headers.CacheControl = "no-store";
        return Ok(ApiResponse<PublicSsoConfigResponse>.Ok(result));
    }
}
