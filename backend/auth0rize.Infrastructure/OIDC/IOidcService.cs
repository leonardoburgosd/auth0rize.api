using System.Security.Claims;

namespace Auth0rize.Infrastructure.OIDC;

public interface IOidcService
{
    Task<AuthorizationCodeResult> GenerateAuthorizationCodeAsync(
        long userId,
        string clientId,
        string redirectUri,
        string? scope,
        string? codeChallenge,
        string? codeChallengeMethod,
        CancellationToken cancellationToken = default);

    Task<TokenExchangeResult> ExchangeCodeForTokensAsync(
        string code,
        string clientId,
        string clientSecret,
        string redirectUri,
        string? codeVerifier,
        CancellationToken cancellationToken = default);

    Task<TokenExchangeResult> RefreshTokensAsync(
        string refreshToken,
        string clientId,
        string clientSecret,
        CancellationToken cancellationToken = default);

    Task<IntrospectResult?> IntrospectTokenAsync(
        string token,
        string? tokenTypeHint,
        CancellationToken cancellationToken = default);

    Task RevokeTokenAsync(
        string token,
        string? tokenTypeHint,
        string? clientId,
        string? clientSecret,
        CancellationToken cancellationToken = default);

    Task<UserInfoResult> GetUserInfoAsync(
        string accessToken,
        CancellationToken cancellationToken = default);

    bool ValidateCodeVerifier(string codeVerifier, string codeChallenge, string codeChallengeMethod);
}

public sealed class AuthorizationCodeResult
{
    public Guid Id { get; init; }
    public string Code { get; init; } = string.Empty;
    public DateTime ExpirationDate { get; init; }
}

public sealed class TokenExchangeResult
{
    public string AccessToken { get; init; } = string.Empty;
    public string RefreshToken { get; init; } = string.Empty;
    public string TokenType { get; init; } = "Bearer";
    public int ExpiresIn { get; init; }
    public string? IdToken { get; init; }
}

public sealed class IntrospectResult
{
    public bool Active { get; init; }
    public string? Sub { get; init; }
    public string? ClientId { get; init; }
    public string? Scope { get; init; }
    public long? Exp { get; init; }
    public long? Iat { get; init; }
    public string? Iss { get; init; }
    public string? TokenType { get; init; }
}

public sealed class UserInfoResult
{
    public long UserId { get; init; }
    public string Email { get; init; } = string.Empty;
    public string? UserName { get; init; }
    public string? FirstName { get; init; }
    public string? LastName { get; init; }
    public bool EmailVerified { get; init; }
    public IReadOnlyList<Claim> Claims { get; init; } = Array.Empty<Claim>();
}
