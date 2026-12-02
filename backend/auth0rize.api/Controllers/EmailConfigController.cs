using Auth0rize.Application.DTOs.Responses;
using Auth0rize.Application.Interfaces;
using Auth0rize.Infrastructure.Email;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Auth0rize.Api.Controllers;

[ApiController]
[Route("api/v1/emailconfig")]
public sealed class EmailConfigController : ControllerBase
{
    private readonly IEmailConfigService _emailConfigService;
    private readonly ISetupService _setupService;
    private readonly IEmailService _emailService;
    private readonly IAuthorizationService _authorizationService;
    private readonly IConfiguration _configuration;

    private const string TestHtml =
        "<div style='font-family:Arial,sans-serif;max-width:520px;margin:0 auto;padding:24px;'>" +
        "<h2 style='color:#0f172a;'>Correo de prueba - Auth0rize</h2>" +
        "<p style='color:#334155;'>Si recibes este correo, la configuración del servicio de correo funciona correctamente.</p>" +
        "</div>";

    public EmailConfigController(
        IEmailConfigService emailConfigService,
        ISetupService setupService,
        IEmailService emailService,
        IAuthorizationService authorizationService,
        IConfiguration configuration)
    {
        _emailConfigService = emailConfigService;
        _setupService = setupService;
        _emailService = emailService;
        _authorizationService = authorizationService;
        _configuration = configuration;
    }

    private bool IsDemoMode() => _configuration.GetValue<bool>("Demo:Enabled");

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<EmailConfigResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        if (await ShouldDenyAsync("administrators.read", cancellationToken)) return Forbid();
        return Ok(ApiResponse<EmailConfigResponse>.Ok(_emailConfigService.Get()));
    }

    [HttpPut]
    [ProducesResponseType(typeof(ApiResponse<EmailConfigResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Update([FromBody] EmailConfigRequest request, CancellationToken cancellationToken)
    {
        if (IsDemoMode())
            return StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail("La configuración de correo está deshabilitada en modo demo."));
        if (await ShouldDenyAsync("administrators.update", cancellationToken)) return Forbid();
        await _emailConfigService.SaveAsync(request, cancellationToken);
        return Ok(ApiResponse<EmailConfigResponse>.Ok(_emailConfigService.Get(), "Configuración de correo guardada."));
    }

    [HttpPost("test")]
    [ProducesResponseType(typeof(ApiResponse<EmailTestResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Test([FromBody] EmailTestRequest request, CancellationToken cancellationToken)
    {
        if (IsDemoMode())
            return StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail("La configuración de correo está deshabilitada en modo demo."));
        if (await ShouldDenyAsync("administrators.update", cancellationToken)) return Forbid();
        if (string.IsNullOrWhiteSpace(request.To))
            throw new Domain.Exceptions.ValidationException("To", "Indica un correo de destino para la prueba.");
        if (!_emailConfigService.IsConfigured())
            throw new Domain.Exceptions.DomainException("EMAIL_NOT_CONFIGURED", "No hay servicio de correo configurado.");

        var to = request.To.Trim();
        try
        {
            await _emailService.SendAsync(to, "Correo de prueba - Auth0rize", TestHtml, cancellationToken);
        }
        catch (Domain.Exceptions.DomainException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new Domain.Exceptions.DomainException("EMAIL_SEND_FAILED", $"No se pudo enviar el correo: {ex.Message}");
        }

        return Ok(ApiResponse<EmailTestResponse>.Ok(
            new EmailTestResponse { Success = true, Message = $"Correo de prueba enviado a {to}." }));
    }

    [HttpDelete]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Delete(CancellationToken cancellationToken)
    {
        if (IsDemoMode())
            return StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail("La configuración de correo está deshabilitada en modo demo."));
        if (await ShouldDenyAsync("administrators.update", cancellationToken)) return Forbid();
        await _emailConfigService.DeleteAsync(cancellationToken);
        return Ok(ApiResponse.Ok("Configuración de correo eliminada."));
    }

    private async Task<bool> ShouldDenyAsync(string policy, CancellationToken cancellationToken)
    {
        var status = await _setupService.GetStatusAsync(cancellationToken);
        if (!status.IsInitialized) return false;
        var result = await _authorizationService.AuthorizeAsync(User, policy);
        return !result.Succeeded;
    }
}
