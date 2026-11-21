using Auth0rize.Application.DTOs.Responses;
using Auth0rize.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Auth0rize.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public sealed class SessionController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ILogger<SessionController> _logger;

    public SessionController(IAuthService authService, ILogger<SessionController> logger)
    {
        _authService = authService;
        _logger = logger;
    }

    [HttpGet]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<SessionResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSessions(CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        var result = await _authService.GetActiveSessionsAsync(userId, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<SessionResponse>>.Ok(result));
    }

    [HttpDelete("{sessionId:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RevokeSession(Guid sessionId, CancellationToken cancellationToken)
    {
        var userId = long.Parse(User.FindFirst("sub")!.Value);
        await _authService.RevokeSessionAsync(userId, sessionId, cancellationToken);
        return Ok(ApiResponse.Ok("Session revoked."));
    }
}
