namespace Auth0rize.Application.DTOs.Responses;

public sealed class SetupVerifyLinkResponse
{
    public string Message { get; init; } = string.Empty;
    public bool MfaRequired { get; init; }
    public bool Activated { get; init; }
    public string? MfaSetupToken { get; init; }
    public string? QrCodeUri { get; init; }
}
