namespace Auth0rize.Domain.Entities;

public class AuthenticationEvent
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public long? ApplicationId { get; set; }
    public long? DomainId { get; set; }
    public long? CompanyId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public bool Success { get; set; }
    public string IpAddress { get; set; } = string.Empty;
    public string UserAgent { get; set; } = string.Empty;
    public string? FailureReason { get; set; }
}
