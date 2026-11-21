using Auth0rize.Application.DTOs.Requests;
using Auth0rize.Application.DTOs.Responses;
using Auth0rize.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Auth0rize.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public sealed class SetupController : ControllerBase
{
    private readonly ISetupService _setupService;
    private readonly ILogger<SetupController> _logger;

    public SetupController(ISetupService setupService, ILogger<SetupController> logger)
    {
        _setupService = setupService;
        _logger = logger;
    }

    [HttpGet("status")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<SetupStatusResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetStatus(CancellationToken cancellationToken)
    {
        var result = await _setupService.GetStatusAsync(cancellationToken);
        return Ok(ApiResponse<SetupStatusResponse>.Ok(result));
    }

    [HttpPost("initialize")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<SetupInitializeResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Initialize([FromBody] SetupInitializeRequest request, CancellationToken cancellationToken)
    {
        var result = await _setupService.InitializeAsync(request, cancellationToken);
        return Ok(ApiResponse<SetupInitializeResponse>.Ok(result));
    }

    [HttpPost("verify-link")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<SetupVerifyLinkResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> VerifyLink([FromBody] SetupVerifyLinkRequest request, CancellationToken cancellationToken)
    {
        var result = await _setupService.VerifyLinkAsync(request, cancellationToken);
        return Ok(ApiResponse<SetupVerifyLinkResponse>.Ok(result));
    }

    [HttpPost("confirm-mfa")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> ConfirmMfa([FromBody] SetupConfirmMfaRequest request, CancellationToken cancellationToken)
    {
        await _setupService.ConfirmMfaAsync(request, cancellationToken);
        return Ok(ApiResponse.Ok("MFA configured. Account activated. You can now sign in."));
    }
}
