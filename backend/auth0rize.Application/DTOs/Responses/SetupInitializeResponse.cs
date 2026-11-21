namespace Auth0rize.Application.DTOs.Responses;

public sealed class SetupInitializeResponse
{
    public string Message { get; init; } = string.Empty;
    public string? ConfirmationLink { get; init; }
    public bool RequiresEmailConfirmation { get; init; }
    public bool MfaRequired { get; init; }
    public string? MfaSetupToken { get; init; }
    public string? QrCodeUri { get; init; }
}
