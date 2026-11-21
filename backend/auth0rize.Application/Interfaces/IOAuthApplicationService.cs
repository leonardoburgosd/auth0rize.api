using Auth0rize.Application.DTOs.Requests;
using Auth0rize.Application.DTOs.Responses;

namespace Auth0rize.Application.Interfaces;

public interface IOAuthApplicationService
{
    Task<AuthorizeCodeResponse> RequestAuthorizationCodeAsync(
        long userId,
        AuthorizeCodeRequest request,
        CancellationToken cancellationToken = default);

    Task<TokenResponse> ExchangeCodeAsync(
        string code,
        string clientId,
        string clientSecret,
        string redirectUri,
        string? codeVerifier,
        CancellationToken cancellationToken = default);

    Task<TokenResponse> RefreshTokenAsync(
        string refreshToken,
        string clientId,
        string clientSecret,
        CancellationToken cancellationToken = default);

    Task<bool> IsRedirectUriRegisteredAsync(
        string clientId,
        string redirectUri,
        CancellationToken cancellationToken = default);

    Task<IntrospectResponse> IntrospectTokenAsync(
        string token,
        string? tokenTypeHint,
        CancellationToken cancellationToken = default);

    Task RevokeTokenAsync(
        string token,
        string? tokenTypeHint,
        string? clientId,
        string? clientSecret,
        CancellationToken cancellationToken = default);

    Task<UserInfoResponse> GetUserInfoAsync(
        string accessToken,
        CancellationToken cancellationToken = default);
}
