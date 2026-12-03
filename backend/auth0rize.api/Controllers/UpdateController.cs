using Auth0rize.Application.DTOs.Responses;
using Auth0rize.Infrastructure.Updates;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Auth0rize.Api.Controllers;

/// <summary>
/// Aviso de nuevas versiones y aplicación de la actualización desde el panel de administración.
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public sealed class UpdateController : ControllerBase
{
    private readonly ISystemUpdateService _systemUpdateService;
    private readonly IConfiguration _configuration;

    public UpdateController(ISystemUpdateService systemUpdateService, IConfiguration configuration)
    {
        _systemUpdateService = systemUpdateService;
        _configuration = configuration;
    }

    private bool IsDemoMode() => _configuration.GetValue<bool>("Demo:Enabled");

    /// <summary>Versión instalada, última publicada y cambios pendientes.</summary>
    [HttpGet("status")]
    [Authorize(Policy = "system.updates")]
    [ProducesResponseType(typeof(ApiResponse<SystemUpdateStatusResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetStatus([FromQuery] bool refresh, CancellationToken cancellationToken)
    {
        var result = await _systemUpdateService.GetStatusAsync(refresh, cancellationToken);
        return Ok(ApiResponse<SystemUpdateStatusResponse>.Ok(result));
    }

    /// <summary>Consulta GitHub de inmediato y devuelve el nuevo estado.</summary>
    [HttpPost("check")]
    [Authorize(Policy = "system.updates")]
    [ProducesResponseType(typeof(ApiResponse<SystemUpdateStatusResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Check(CancellationToken cancellationToken)
    {
        var result = await _systemUpdateService.CheckAsync(cancellationToken);
        return Ok(ApiResponse<SystemUpdateStatusResponse>.Ok(result, "Comprobación completada."));
    }

    /// <summary>Descarga el paquete completo de la nueva versión y lo deja listo para aplicar.</summary>
    [HttpPost("download")]
    [Authorize(Policy = "system.updates.manage")]
    [ProducesResponseType(typeof(ApiResponse<SystemUpdateStatusResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Download(CancellationToken cancellationToken)
    {
        if (IsDemoMode())
            return StatusCode(StatusCodes.Status403Forbidden,
                ApiResponse.Fail("Las actualizaciones están deshabilitadas en modo demo."));

        try
        {
            var result = await _systemUpdateService.DownloadAsync(cancellationToken);
            return Ok(ApiResponse<SystemUpdateStatusResponse>.Ok(result, "Actualización descargada."));
        }
        catch (InvalidOperationException ex)
        {
            return UnprocessableEntity(ApiResponse.Fail(ex.Message));
        }
    }

    /// <summary>Inicia la actualización descargada según el modo de despliegue configurado.</summary>
    [HttpPost("apply")]
    [Authorize(Policy = "system.updates.manage")]
    [ProducesResponseType(typeof(ApiResponse<SystemUpdateApplyResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Apply(CancellationToken cancellationToken)
    {
        if (IsDemoMode())
            return StatusCode(StatusCodes.Status403Forbidden,
                ApiResponse.Fail("Las actualizaciones están deshabilitadas en modo demo."));

        try
        {
            var result = await _systemUpdateService.ApplyAsync(cancellationToken);
            return Ok(ApiResponse<SystemUpdateApplyResponse>.Ok(result, result.Message));
        }
        catch (InvalidOperationException ex)
        {
            return UnprocessableEntity(ApiResponse.Fail(ex.Message));
        }
    }

    /// <summary>Descarta la descarga pendiente y deja de nuevo el aviso de nueva versión.</summary>
    [HttpPost("cancel")]
    [Authorize(Policy = "system.updates.manage")]
    [ProducesResponseType(typeof(ApiResponse<SystemUpdateStatusResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Cancel(CancellationToken cancellationToken)
    {
        var result = await _systemUpdateService.CancelAsync(cancellationToken);
        return Ok(ApiResponse<SystemUpdateStatusResponse>.Ok(result, "Descarga descartada."));
    }
}
