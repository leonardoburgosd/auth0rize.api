namespace Auth0rize.Application.DTOs.Responses;

public sealed class LoginResponse
{
    public long UserId { get; init; }
    public string Email { get; init; } = string.Empty;
    public string UserName { get; init; } = string.Empty;
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public bool IsConfirmed { get; init; }
    public bool IsMfaActive { get; init; }
    public Guid? MfaChallengeId { get; init; }
    public bool RequiresMfa { get; init; }
    public string? AccessToken { get; init; }
    public string? RefreshToken { get; init; }
    public int? ExpiresIn { get; init; }
    public string? TokenType { get; init; }
}
