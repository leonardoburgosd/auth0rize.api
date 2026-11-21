namespace Auth0rize.Application.DTOs.Responses;

public sealed class MfaStatusResponse
{
    public long Id { get; init; }
    public bool IsEnabled { get; init; }
    public bool IsVerified { get; init; }
    public string MfaType { get; init; } = string.Empty;
    public DateTime? SetupDate { get; init; }
    public bool IsSuperAdmin { get; init; }
    public bool CanDisable { get; init; }
    public int SuperAdminCount { get; init; }
}
