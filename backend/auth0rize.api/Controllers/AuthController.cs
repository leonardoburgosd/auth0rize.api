using Auth0rize.Application.DTOs.Requests;
using Auth0rize.Application.DTOs.Responses;
using Auth0rize.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Auth0rize.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(IAuthService authService, ILogger<AuthController> logger)
    {
        _authService = authService;
        _logger = logger;
    }

    [HttpPost("identify")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<IdentifyResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Identify([FromBody] IdentifyRequest request, CancellationToken cancellationToken)
    {
        var exists = await _authService.IdentifyUserAsync(request.EmailOrUserName, cancellationToken);
        return Ok(ApiResponse<IdentifyResponse>.Ok(new IdentifyResponse { Exists = exists }));
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<LoginResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var loginRequest = request with
        {
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
            UserAgent = Request.Headers.UserAgent.ToString()
        };

        var result = await _authService.LoginAsync(loginRequest, cancellationToken);
        return Ok(ApiResponse<LoginResponse>.Ok(result));
    }

    [HttpPost("login/mfa")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<LoginResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> LoginMfa([FromBody] LoginMfaRequest request, CancellationToken cancellationToken)
    {
        var mfaRequest = new LoginMfaRequest
        {
            ChallengeId = request.ChallengeId,
            Code = request.Code,
            ClientId = request.ClientId,
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
            UserAgent = Request.Headers.UserAgent.ToString()
        };

        var result = await _authService.LoginMfaAsync(mfaRequest, cancellationToken);
        return Ok(ApiResponse<LoginResponse>.Ok(result));
    }

    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<LoginResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken cancellationToken)
    {
        var registerRequest = request with
        {
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
            UserAgent = Request.Headers.UserAgent.ToString()
        };

        var result = await _authService.RegisterAsync(registerRequest, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<LoginResponse>.Ok(result));
    }

    [HttpPost("confirm-email")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ConfirmEmail([FromBody] ConfirmEmailRequest request, CancellationToken cancellationToken)
    {
        await _authService.ConfirmEmailAsync(request, cancellationToken);
        return Ok(ApiResponse.Ok("Email confirmed successfully."));
    }

    [HttpPost("resend-confirmation")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> ResendConfirmation([FromBody] ResendConfirmationRequest request, CancellationToken cancellationToken)
    {
        await _authService.ResendConfirmationAsync(request, cancellationToken);
        return Ok(ApiResponse.Ok("Confirmation email sent."));
    }

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        await _authService.ForgotPasswordAsync(request, cancellationToken);
        return Ok(ApiResponse.Ok("Password reset email sent."));
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        await _authService.ResetPasswordAsync(request, cancellationToken);
        return Ok(ApiResponse.Ok("Password reset successfully."));
    }

    [HttpPost("change-password")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        await _authService.ChangePasswordAsync(userId, request, cancellationToken);
        return Ok(ApiResponse.Ok("Password changed successfully."));
    }

    [HttpPost("refresh-token")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> RefreshToken([FromBody] TokenRequest request, CancellationToken cancellationToken)
    {
        var result = await _authService.RefreshTokenAsync(request.RefreshToken, request.ClientId, request.ClientSecret, cancellationToken);
        return Ok(ApiResponse<AuthResponse>.Ok(result));
    }

    [HttpPost("revoke-token")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> RevokeToken([FromBody] RevokeRequest request, CancellationToken cancellationToken)
    {
        await _authService.RevokeTokenAsync(request.Token, request.ClientId, request.ClientSecret, cancellationToken);
        return Ok(ApiResponse.Ok("Token revoked."));
    }

    [HttpPost("introspect")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<TokenIntrospectResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Introspect([FromBody] IntrospectRequest request, CancellationToken cancellationToken)
    {
        var result = await _authService.IntrospectTokenAsync(request.Token, request.ClientId, cancellationToken);
        return Ok(ApiResponse<TokenIntrospectResponse>.Ok(result));
    }

    [HttpGet("sessions")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<SessionResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSessions(CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        var result = await _authService.GetActiveSessionsAsync(userId, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<SessionResponse>>.Ok(result));
    }

    [HttpDelete("sessions/{sessionId:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RevokeSession(Guid sessionId, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        await _authService.RevokeSessionAsync(userId, sessionId, cancellationToken);
        return Ok(ApiResponse.Ok("Session revoked."));
    }

    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        await _authService.LogoutAllAsync(
            userId,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            Request.Headers.UserAgent.ToString(),
            cancellationToken);
        return Ok(ApiResponse.Ok("Logged out."));
    }
}
