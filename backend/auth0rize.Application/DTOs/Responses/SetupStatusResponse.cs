namespace Auth0rize.Application.DTOs.Responses;

public sealed class SetupStatusResponse
{
    public bool IsInitialized { get; init; }
    public DateTime? InitializationDate { get; init; }
    public long? SystemOwnerId { get; init; }
    public bool RequireOwnerMfa { get; init; }
    public bool RequireEmailConfirmation { get; init; }
    public bool HasActiveSuperadmin { get; init; }
    public bool HasPendingSuperadmin { get; init; }
    public bool SmtpConfigured { get; init; }
    public bool IsDemo { get; init; }
}
