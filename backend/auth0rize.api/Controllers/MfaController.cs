using Auth0rize.Application.DTOs.Requests;
using Auth0rize.Application.DTOs.Responses;
using Auth0rize.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Auth0rize.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public sealed class MfaController : ControllerBase
{
    private readonly IMfaApplicationService _mfaService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<MfaController> _logger;

    public MfaController(IMfaApplicationService mfaService, IConfiguration configuration, ILogger<MfaController> logger)
    {
        _mfaService = mfaService;
        _configuration = configuration;
        _logger = logger;
    }

    private bool IsDemoMode() => _configuration.GetValue<bool>("Demo:Enabled");

    [HttpPost("setup")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<MfaSetupResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Setup([FromBody] MfaSetupRequest request, CancellationToken cancellationToken)
    {
        if (IsDemoMode())
        {
            return StatusCode(StatusCodes.Status403Forbidden,
                ApiResponse.Fail("MFA setup is disabled in demo mode."));
        }

        var result = await _mfaService.SetupAsync(request, cancellationToken);
        return Ok(ApiResponse<MfaSetupResponse>.Ok(result));
    }

    [HttpPost("confirm")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Confirm([FromBody] MfaConfirmRequest request, CancellationToken cancellationToken)
    {
        if (IsDemoMode())
        {
            return StatusCode(StatusCodes.Status403Forbidden,
                ApiResponse.Fail("MFA confirmation is disabled in demo mode."));
        }

        await _mfaService.ConfirmAsync(request, cancellationToken);
        return Ok(ApiResponse.Ok("MFA confirmed successfully."));
    }

    [HttpPost("disable")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Disable([FromBody] MfaDisableRequest request, CancellationToken cancellationToken)
    {
        await _mfaService.DisableAsync(request, cancellationToken);
        return Ok(ApiResponse.Ok("MFA disabled."));
    }

    [HttpPost("verify")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<MfaVerifyResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Verify([FromBody] MfaVerifyRequest request, CancellationToken cancellationToken)
    {
        var result = await _mfaService.VerifyAsync(request, cancellationToken);
        return Ok(ApiResponse<MfaVerifyResponse>.Ok(result));
    }

    [HttpGet("status/{userId:long}")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<MfaStatusResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetStatus(long userId, CancellationToken cancellationToken)
    {
        var result = await _mfaService.GetStatusAsync(userId, cancellationToken);
        return Ok(ApiResponse<MfaStatusResponse>.Ok(result));
    }
}
