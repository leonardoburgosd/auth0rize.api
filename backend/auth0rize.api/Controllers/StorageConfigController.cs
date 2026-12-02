using Auth0rize.Application.DTOs.Responses;
using Auth0rize.Application.Interfaces;
using Auth0rize.Infrastructure.Storage;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Auth0rize.Api.Controllers;

[ApiController]
[Route("api/v1/storageconfig")]
public sealed class StorageConfigController : ControllerBase
{
    private readonly IStorageConfigService _storageConfigService;
    private readonly ISetupService _setupService;
    private readonly IAuthorizationService _authorizationService;
    private readonly IConfiguration _configuration;

    public StorageConfigController(
        IStorageConfigService storageConfigService,
        ISetupService setupService,
        IAuthorizationService authorizationService,
        IConfiguration configuration)
    {
        _storageConfigService = storageConfigService;
        _setupService = setupService;
        _authorizationService = authorizationService;
        _configuration = configuration;
    }

    private bool IsDemoMode() => _configuration.GetValue<bool>("Demo:Enabled");

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<StorageConfigResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        if (await ShouldDenyAsync("administrators.read", cancellationToken)) return Forbid();
        return Ok(ApiResponse<StorageConfigResponse>.Ok(_storageConfigService.Get()));
    }

    [HttpPut]
    [ProducesResponseType(typeof(ApiResponse<StorageConfigResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Update([FromBody] StorageConfigRequest request, CancellationToken cancellationToken)
    {
        if (IsDemoMode())
            return StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail("La configuración de archivos está deshabilitada en modo demo."));
        if (await ShouldDenyAsync("administrators.update", cancellationToken)) return Forbid();
        await _storageConfigService.SaveAsync(request, cancellationToken);
        return Ok(ApiResponse<StorageConfigResponse>.Ok(_storageConfigService.Get(), "Configuración de archivos guardada."));
    }

    [HttpDelete]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Delete(CancellationToken cancellationToken)
    {
        if (IsDemoMode())
            return StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail("La configuración de archivos está deshabilitada en modo demo."));
        if (await ShouldDenyAsync("administrators.update", cancellationToken)) return Forbid();
        await _storageConfigService.DeleteAsync(cancellationToken);
        return Ok(ApiResponse.Ok("Configuración de archivos eliminada."));
    }

    private async Task<bool> ShouldDenyAsync(string policy, CancellationToken cancellationToken)
    {
        var status = await _setupService.GetStatusAsync(cancellationToken);
        if (!status.IsInitialized) return false;
        var result = await _authorizationService.AuthorizeAsync(User, policy);
        return !result.Succeeded;
    }
}
