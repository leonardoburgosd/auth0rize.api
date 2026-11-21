namespace Auth0rize.Application.DTOs.Responses;

public sealed class MfaVerifyResponse
{
    public bool IsValid { get; init; }
    public bool IsLockedOut { get; init; }
    public string? Message { get; init; }
}
