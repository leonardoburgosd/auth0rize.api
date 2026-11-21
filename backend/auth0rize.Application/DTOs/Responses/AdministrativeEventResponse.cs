namespace Auth0rize.Application.DTOs.Responses;

public sealed class AdministrativeEventResponse
{
    public long Id { get; init; }
    public long UserId { get; init; }
    public long? DomainId { get; init; }
    public long? CompanyId { get; init; }
    public long? ApplicationId { get; init; }
    public long? TargetUserId { get; init; }
    public string EventType { get; init; } = string.Empty;
    public string EntityType { get; init; } = string.Empty;
    public string? EntityId { get; init; }
    public string Description { get; init; } = string.Empty;
    public string IpAddress { get; init; } = string.Empty;
    public string UserAgent { get; init; } = string.Empty;
    public DateTime RegistrationDate { get; init; }
}
