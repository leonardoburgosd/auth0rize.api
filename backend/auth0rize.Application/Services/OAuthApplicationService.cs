using Auth0rize.Application.DTOs.Requests;
using Auth0rize.Application.DTOs.Responses;
using Auth0rize.Application.Interfaces;
using Auth0rize.Infrastructure.Data;
using Auth0rize.Infrastructure.OIDC;
using Dapper;

namespace Auth0rize.Application.Services;

public sealed class OAuthApplicationService(
    IOidcService oidcService,
    IPostgresConnectionFactory db,
    IApplicationAccessService applicationAccess) : IOAuthApplicationService
{
    private const string IsRedirectUriRegisteredSql = """
        SELECT COUNT(1)
        FROM application.ApplicationRedirectUri aru
        INNER JOIN application.Application a ON a.Id = aru.ApplicationId
        WHERE a.ClientId = @ClientId AND a.IsDeleted = FALSE AND a.IsActive = TRUE
          AND aru.IsActive = TRUE AND LOWER(aru.RedirectUri) = LOWER(@RedirectUri)
        """;

    public async Task<AuthorizeCodeResponse> RequestAuthorizationCodeAsync(
        long userId,
        AuthorizeCodeRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrEmpty(request.CodeChallenge) &&
            request.CodeChallengeMethod is not ("S256" or "plain"))
            throw new InvalidOperationException("code_challenge_method must be 'S256' or 'plain'.");

        await applicationAccess.EnsureCanAuthenticateAsync(userId, request.ClientId, cancellationToken);

        var result = await oidcService.GenerateAuthorizationCodeAsync(
            userId,
            request.ClientId,
            request.RedirectUri,
            request.Scope,
            request.CodeChallenge,
            request.CodeChallengeMethod,
            cancellationToken);

        return new AuthorizeCodeResponse
        {
            Code = result.Code,
            State = request.State,
            RedirectUri = request.RedirectUri
        };
    }

    public async Task<TokenResponse> ExchangeCodeAsync(
        string code,
        string clientId,
        string clientSecret,
        string redirectUri,
        string? codeVerifier,
        CancellationToken cancellationToken = default)
    {
        var result = await oidcService.ExchangeCodeForTokensAsync(code, clientId, clientSecret, redirectUri, codeVerifier, cancellationToken);
        return MapToken(result);
    }

    public async Task<TokenResponse> RefreshTokenAsync(
        string refreshToken,
        string clientId,
        string clientSecret,
        CancellationToken cancellationToken = default)
    {
        var result = await oidcService.RefreshTokensAsync(refreshToken, clientId, clientSecret, cancellationToken);
        return MapToken(result);
    }

    public async Task<bool> IsRedirectUriRegisteredAsync(
        string clientId,
        string redirectUri,
        CancellationToken cancellationToken = default)
    {
        await using var connection = db.CreateConnection();
        var count = await connection.ExecuteScalarAsync<int>(IsRedirectUriRegisteredSql, new { ClientId = clientId, RedirectUri = redirectUri });
        return count > 0;
    }

    public async Task<IntrospectResponse> IntrospectTokenAsync(
        string token,
        string? tokenTypeHint,
        CancellationToken cancellationToken = default)
    {
        var result = await oidcService.IntrospectTokenAsync(token, tokenTypeHint, cancellationToken);
        if (result is null)
            return new IntrospectResponse { Active = false };

        return new IntrospectResponse
        {
            Active = result.Active,
            Sub = result.Sub,
            ClientId = result.ClientId,
            Scope = result.Scope,
            Exp = result.Exp,
            Iat = result.Iat,
            Iss = result.Iss,
            TokenType = result.TokenType
        };
    }

    public Task RevokeTokenAsync(
        string token,
        string? tokenTypeHint,
        string? clientId,
        string? clientSecret,
        CancellationToken cancellationToken = default)
    {
        return oidcService.RevokeTokenAsync(token, tokenTypeHint, clientId, clientSecret, cancellationToken);
    }

    public async Task<UserInfoResponse> GetUserInfoAsync(
        string accessToken,
        CancellationToken cancellationToken = default)
    {
        var result = await oidcService.GetUserInfoAsync(accessToken, cancellationToken);
        return new UserInfoResponse
        {
            UserId = result.UserId,
            Email = result.Email,
            UserName = result.UserName,
            FirstName = result.FirstName,
            LastName = result.LastName,
            EmailVerified = result.EmailVerified
        };
    }

    private static TokenResponse MapToken(TokenExchangeResult result)
    {
        return new TokenResponse
        {
            AccessToken = result.AccessToken,
            RefreshToken = result.RefreshToken,
            TokenType = result.TokenType,
            ExpiresIn = result.ExpiresIn,
            IdToken = result.IdToken
        };
    }
}
