using Auth0rize.Application.DTOs.Requests;
using Auth0rize.Application.DTOs.Responses;

namespace Auth0rize.Application.Interfaces;

public interface IAuthService
{
    Task<bool> IdentifyUserAsync(string emailOrUserName, CancellationToken cancellationToken = default);
    Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task<LoginResponse> LoginMfaAsync(LoginMfaRequest request, CancellationToken cancellationToken = default);
    Task<LoginResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);
    Task ConfirmEmailAsync(ConfirmEmailRequest request, CancellationToken cancellationToken = default);
    Task ResendConfirmationAsync(ResendConfirmationRequest request, CancellationToken cancellationToken = default);
    Task ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default);
    Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default);
    Task ChangePasswordAsync(long userId, ChangePasswordRequest request, CancellationToken cancellationToken = default);
    Task LogoutAsync(long userId, Guid sessionId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default);
    Task LogoutAllAsync(long userId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default);
    Task<AuthResponse> RefreshTokenAsync(string refreshToken, string clientId, string? clientSecret = null, CancellationToken cancellationToken = default);
    Task RevokeTokenAsync(string token, string clientId, string? clientSecret = null, CancellationToken cancellationToken = default);
    Task<TokenIntrospectResponse> IntrospectTokenAsync(string token, string clientId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SessionResponse>> GetActiveSessionsAsync(long userId, CancellationToken cancellationToken = default);
    Task RevokeSessionAsync(long userId, Guid sessionId, CancellationToken cancellationToken = default);
}
