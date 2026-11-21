namespace Auth0rize.Domain.Entities;

public class AdministrativeEvent
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public long? DomainId { get; set; }
    public long? CompanyId { get; set; }
    public long? ApplicationId { get; set; }
    public long? TargetUserId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string? EntityId { get; set; }
    public string Description { get; set; } = string.Empty;
    public string IpAddress { get; set; } = string.Empty;
    public string UserAgent { get; set; } = string.Empty;
}
