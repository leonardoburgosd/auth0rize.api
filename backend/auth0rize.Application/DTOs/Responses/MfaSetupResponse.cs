namespace Auth0rize.Application.DTOs.Responses;

public sealed class MfaSetupResponse
{
    public long UserMfaId { get; init; }
    public string Secret { get; init; } = string.Empty;
    public string QrCodeUri { get; init; } = string.Empty;
    public IReadOnlyList<string> BackupCodes { get; init; } = Array.Empty<string>();
}
