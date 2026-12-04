using Auth0rize.Api.Filters;
using Auth0rize.Application.DTOs.Requests;
using Auth0rize.Application.DTOs.Responses;
using Auth0rize.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Auth0rize.Api.Controllers;

[ApiController]
public sealed class OAuthController : ControllerBase
{
    private readonly IOAuthApplicationService _oauthApplicationService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<OAuthController> _logger;

    public OAuthController(
        IOAuthApplicationService oauthApplicationService,
        IConfiguration configuration,
        ILogger<OAuthController> logger)
    {
        _oauthApplicationService = oauthApplicationService;
        _configuration = configuration;
        _logger = logger;
    }

    [HttpGet(".well-known/openid-configuration")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public IActionResult GetOpenIdConfiguration()
    {
        var issuer = $"{Request.Scheme}://{Request.Host}";

        var configuration = new
        {
            issuer,
            authorization_endpoint = $"{issuer}/oauth/authorize",
            token_endpoint = $"{issuer}/oauth/token",
            userinfo_endpoint = $"{issuer}/oauth/userinfo",
            jwks_uri = $"{issuer}/.well-known/jwks.json",
            introspection_endpoint = $"{issuer}/oauth/introspect",
            revocation_endpoint = $"{issuer}/oauth/revoke",
            response_types_supported = new[] { "code" },
            subject_types_supported = new[] { "public" },
            id_token_signing_alg_values_supported = new[] { "HS256" },
            scopes_supported = new[] { "openid", "profile", "email" },
            claims_supported = new[] { "sub", "email", "name", "given_name", "family_name", "preferred_username", "email_verified" },
            token_endpoint_auth_methods_supported = new[] { "client_secret_basic", "client_secret_post" },
            grant_types_supported = new[] { "authorization_code", "refresh_token" }
        };

        return Ok(configuration);
    }

    [HttpGet(".well-known/jwks.json")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public IActionResult GetJsonWebKeySet()
    {
        var jwks = new
        {
            keys = new object[]
            {
                new
                {
                    kty = "oct",
                    kid = "auth0rize-key",
                    alg = "HS256",
                    use = "sig"
                }
            }
        };

        return Ok(jwks);
    }

    [HttpGet("oauth/authorize")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(object), StatusCodes.Status302Found)]
    public async Task<IActionResult> Authorize(CancellationToken cancellationToken)
    {
        var request = new AuthorizeRequest
        {
            ResponseType = Request.Query["response_type"].ToString(),
            ClientId = Request.Query["client_id"].ToString(),
            RedirectUri = Request.Query["redirect_uri"].ToString(),
            Scope = NullIfEmpty(Request.Query["scope"].ToString()),
            State = NullIfEmpty(Request.Query["state"].ToString()),
            CodeChallenge = NullIfEmpty(Request.Query["code_challenge"].ToString()),
            CodeChallengeMethod = NullIfEmpty(Request.Query["code_challenge_method"].ToString()),
            UserId = long.TryParse(Request.Query["user_id"], out var parsedUserId) ? parsedUserId : null
        };

        if (string.IsNullOrEmpty(request.ClientId) || string.IsNullOrEmpty(request.RedirectUri))
        {
            return BadRequest(new { error = "invalid_request", error_description = "client_id and redirect_uri are required." });
        }

        if (string.IsNullOrEmpty(request.ResponseType))
        {
            return BadRequest(new { error = "invalid_request", error_description = "response_type is required." });
        }

        if (request.ResponseType != "code")
        {
            return BadRequest(new { error = "unsupported_response_type", error_description = "Only 'code' response type is supported." });
        }

        var registered = await _oauthApplicationService.IsRedirectUriRegisteredAsync(request.ClientId, request.RedirectUri, cancellationToken);
        if (!registered)
        {
            _logger.LogWarning("Rejected authorize request: unknown client_id or unregistered redirect_uri. ClientId={ClientId}", request.ClientId);
            return BadRequest(new { error = "invalid_request", error_description = "Unknown client_id or unregistered redirect_uri." });
        }

        // La UI de login vive en el portal (SPA): renderiza el diseño que el
        // dominio tenga configurado para cada vista. Se conserva el client_id de la
        // aplicación para que la sesión se audite con el origen correcto.
        var portalBaseUrl = (_configuration["Sso:PortalBaseUrl"]
            ?? _configuration["Frontend:BaseUrl"]
            ?? "http://localhost:4200").TrimEnd('/');
        var loginUrl =
            $"{portalBaseUrl}/login?client_id={Uri.EscapeDataString(request.ClientId)}" +
            $"&redirect_uri={Uri.EscapeDataString(request.RedirectUri)}" +
            $"&scope={Uri.EscapeDataString(request.Scope ?? string.Empty)}" +
            $"&state={Uri.EscapeDataString(request.State ?? string.Empty)}" +
            $"&code_challenge={Uri.EscapeDataString(request.CodeChallenge ?? string.Empty)}" +
            $"&code_challenge_method={Uri.EscapeDataString(request.CodeChallengeMethod ?? string.Empty)}";

        // Dominio opcional: el portal carga las plantillas de ese dominio.
        var domain = Request.Query["domain"].ToString();
        if (!string.IsNullOrWhiteSpace(domain))
        {
            loginUrl += $"&domain={Uri.EscapeDataString(domain)}";
        }

        return Redirect(loginUrl);
    }

    [HttpPost("oauth/authorize")]
    [Authorize]
    [ProducesResponseType(typeof(AuthorizeCodeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RequestAuthorizationCode([FromBody] AuthorizeCodeRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(request.ClientId) || string.IsNullOrEmpty(request.RedirectUri))
        {
            return BadRequest(new { error = "invalid_request", error_description = "client_id and redirect_uri are required." });
        }

        if (string.IsNullOrEmpty(request.ResponseType))
        {
            return BadRequest(new { error = "invalid_request", error_description = "response_type is required." });
        }

        if (request.ResponseType != "code")
        {
            return BadRequest(new { error = "unsupported_response_type", error_description = "Only 'code' response type is supported." });
        }

        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)
            ?? User.FindFirst("sub")
            ?? User.FindFirst("UserId");
        if (userIdClaim is null || !long.TryParse(userIdClaim.Value, out var userId))
        {
            return Unauthorized();
        }

        try
        {
            var result = await _oauthApplicationService.RequestAuthorizationCodeAsync(userId, request, cancellationToken);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Authorization code request rejected. ClientId={ClientId}", request.ClientId);
            return BadRequest(new { error = "invalid_request", error_description = ex.Message });
        }
    }

    private static string? NullIfEmpty(string value) => string.IsNullOrEmpty(value) ? null : value;

    [HttpPost("oauth/token")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(TokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Token([FromBody] TokenRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(request.GrantType))
        {
            return BadRequest(new { error = "invalid_request", error_description = "grant_type is required." });
        }

        var clientSecret = request.ClientSecret;
        if (string.IsNullOrEmpty(clientSecret))
            clientSecret = TryReadBasicClientSecret() ?? string.Empty;

        switch (request.GrantType)
        {
            case "authorization_code":
                if (string.IsNullOrEmpty(request.Code) || string.IsNullOrEmpty(request.ClientId) || string.IsNullOrEmpty(request.RedirectUri))
                {
                    return BadRequest(new { error = "invalid_request", error_description = "code, client_id, and redirect_uri are required." });
                }

                try
                {
                    var result = await _oauthApplicationService.ExchangeCodeAsync(
                        request.Code, request.ClientId, clientSecret,
                        request.RedirectUri, request.CodeVerifier, cancellationToken);

                    return Ok(result);
                }
                catch (UnauthorizedAccessException ex)
                {
                    _logger.LogWarning(ex, "Token endpoint rejected client authentication.");
                    return BadRequest(new { error = "invalid_client", error_description = ex.Message });
                }
                catch (InvalidOperationException ex)
                {
                    _logger.LogWarning(ex, "Token endpoint rejected authorization code exchange.");
                    return BadRequest(new { error = "invalid_grant", error_description = ex.Message });
                }

            case "refresh_token":
                if (string.IsNullOrEmpty(request.RefreshToken))
                {
                    return BadRequest(new { error = "invalid_request", error_description = "refresh_token is required." });
                }

                try
                {
                    var refreshResult = await _oauthApplicationService.RefreshTokenAsync(
                        request.RefreshToken, request.ClientId, clientSecret, cancellationToken);

                    return Ok(refreshResult);
                }
                catch (UnauthorizedAccessException ex)
                {
                    _logger.LogWarning(ex, "Token endpoint rejected client authentication.");
                    return BadRequest(new { error = "invalid_client", error_description = ex.Message });
                }
                catch (InvalidOperationException ex)
                {
                    _logger.LogWarning(ex, "Token endpoint rejected refresh token.");
                    return BadRequest(new { error = "invalid_grant", error_description = ex.Message });
                }

            default:
                return BadRequest(new { error = "unsupported_grant_type", error_description = $"Grant type '{request.GrantType}' is not supported." });
        }
    }

    [HttpPost("oauth/introspect")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IntrospectResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Introspect([FromBody] IntrospectRequest request, CancellationToken cancellationToken)
    {
        var result = await _oauthApplicationService.IntrospectTokenAsync(request.Token, request.TokenTypeHint, cancellationToken);
        return Ok(result);
    }

    private string? TryReadBasicClientSecret()
    {
        var header = Request.Headers.Authorization.ToString();
        if (!header.StartsWith("Basic ", StringComparison.OrdinalIgnoreCase))
            return null;

        try
        {
            var decoded = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(header["Basic ".Length..].Trim()));
            var separatorIndex = decoded.IndexOf(':');
            if (separatorIndex < 0)
                return null;

            return Uri.UnescapeDataString(decoded[(separatorIndex + 1)..]);
        }
        catch (FormatException)
        {
            return null;
        }
    }

    [HttpPost("oauth/revoke")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Revoke([FromBody] RevokeRequest request, CancellationToken cancellationToken)
    {
        await _oauthApplicationService.RevokeTokenAsync(request.Token, request.TokenTypeHint, request.ClientId, request.ClientSecret, cancellationToken);
        return Ok();
    }

    [HttpGet("oauth/userinfo")]
    [Authorize]
    [ProducesResponseType(typeof(UserInfoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> UserInfo(CancellationToken cancellationToken)
    {
        var accessToken = Request.Headers.Authorization.ToString().Replace("Bearer ", string.Empty);
        var result = await _oauthApplicationService.GetUserInfoAsync(accessToken, cancellationToken);
        return Ok(result);
    }
}
