namespace Auth0rize.Application.DTOs.Responses;

public sealed class AuditEventResponse
{
    public long Id { get; init; }
    public long? UserId { get; init; }
    public long? ApplicationId { get; init; }
    public long? DomainId { get; init; }
    public long? CompanyId { get; init; }
    public string EventType { get; init; } = string.Empty;
    public bool Success { get; init; }
    public string IpAddress { get; init; } = string.Empty;
    public string UserAgent { get; init; } = string.Empty;
    public string? FailureReason { get; init; }
    public DateTime RegistrationDate { get; init; }
    public string UserEmail { get; init; } = string.Empty;
    public string UserName { get; init; } = string.Empty;
    public string UserFullName { get; init; } = string.Empty;
    public string ApplicationName { get; init; } = string.Empty;
    public string ApplicationClientId { get; init; } = string.Empty;
    public string DomainName { get; init; } = string.Empty;
    public string CompanyName { get; init; } = string.Empty;

    /// <summary>PLATFORM = login del dashboard administrativo; APPLICATION = app integrada; UNKNOWN = sin aplicación identificada.</summary>
    public string Source { get; init; } = "UNKNOWN";
}
