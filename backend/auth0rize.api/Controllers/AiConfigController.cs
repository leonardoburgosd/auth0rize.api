using Auth0rize.Application.DTOs.Responses;
using Auth0rize.Application.Interfaces;
using Auth0rize.Infrastructure.AI;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Auth0rize.Api.Controllers;

[ApiController]
[Route("api/v1/aiconfig")]
public sealed class AiConfigController : ControllerBase
{
    private readonly IAiConfigService _aiConfigService;
    private readonly IAiChatService _aiChatService;
    private readonly IAiModelCatalogService _aiModelCatalogService;
    private readonly ISetupService _setupService;
    private readonly IAuthorizationService _authorizationService;
    private readonly IConfiguration _configuration;

    public AiConfigController(
        IAiConfigService aiConfigService,
        IAiChatService aiChatService,
        IAiModelCatalogService aiModelCatalogService,
        ISetupService setupService,
        IAuthorizationService authorizationService,
        IConfiguration configuration)
    {
        _aiConfigService = aiConfigService;
        _aiChatService = aiChatService;
        _aiModelCatalogService = aiModelCatalogService;
        _setupService = setupService;
        _authorizationService = authorizationService;
        _configuration = configuration;
    }

    private bool IsDemoMode() => _configuration.GetValue<bool>("Demo:Enabled");

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<AiConfigResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        if (await ShouldDenyAsync("administrators.read", cancellationToken)) return Forbid();
        return Ok(ApiResponse<AiConfigResponse>.Ok(_aiConfigService.Get()));
    }

    [HttpPost("models")]
    [ProducesResponseType(typeof(ApiResponse<AiModelsResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ListModels([FromBody] AiModelsRequest request, CancellationToken cancellationToken)
    {
        if (IsDemoMode())
            return StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail("La configuración de IA está deshabilitada en modo demo."));
        if (await ShouldDenyAsync("administrators.read", cancellationToken)) return Forbid();
        var response = await _aiModelCatalogService.ListAsync(request, cancellationToken);
        return Ok(ApiResponse<AiModelsResponse>.Ok(response, $"{response.Models.Count} modelos disponibles."));
    }

    [HttpPut]
    [ProducesResponseType(typeof(ApiResponse<AiConfigResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Update([FromBody] AiConfigRequest request, CancellationToken cancellationToken)
    {
        if (IsDemoMode())
            return StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail("La configuración de IA está deshabilitada en modo demo."));
        if (await ShouldDenyAsync("administrators.update", cancellationToken)) return Forbid();
        await _aiConfigService.SaveAsync(request, cancellationToken);
        return Ok(ApiResponse<AiConfigResponse>.Ok(_aiConfigService.Get(), "Configuración de IA guardada."));
    }

    [HttpPost("test")]
    [ProducesResponseType(typeof(ApiResponse<AiTestResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Test([FromBody] AiTestRequest request, CancellationToken cancellationToken)
    {
        if (IsDemoMode())
            return StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail("La configuración de IA está deshabilitada en modo demo."));
        if (await ShouldDenyAsync("administrators.update", cancellationToken)) return Forbid();
        if (!_aiConfigService.IsConfigured())
            throw new Domain.Exceptions.DomainException("AI_NOT_CONFIGURED", "No hay servicio de IA configurado.");

        var prompt = string.IsNullOrWhiteSpace(request.Prompt) ? "ping" : request.Prompt.Trim();
        try
        {
            var reply = await _aiChatService.CompleteAsync(prompt, cancellationToken);
            return Ok(ApiResponse<AiTestResponse>.Ok(
                new AiTestResponse { Success = true, Message = "Respuesta recibida del proveedor de IA.", Reply = reply }));
        }
        catch (Domain.Exceptions.DomainException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new Domain.Exceptions.DomainException("AI_TEST_FAILED", $"No se pudo consultar el proveedor de IA: {ex.Message}");
        }
    }

    [HttpDelete]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Delete(CancellationToken cancellationToken)
    {
        if (IsDemoMode())
            return StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail("La configuración de IA está deshabilitada en modo demo."));
        if (await ShouldDenyAsync("administrators.update", cancellationToken)) return Forbid();
        await _aiConfigService.DeleteAsync(cancellationToken);
        return Ok(ApiResponse.Ok("Configuración de IA eliminada."));
    }

    private async Task<bool> ShouldDenyAsync(string policy, CancellationToken cancellationToken)
    {
        var status = await _setupService.GetStatusAsync(cancellationToken);
        if (!status.IsInitialized) return false;
        var result = await _authorizationService.AuthorizeAsync(User, policy);
        return !result.Succeeded;
    }
}
