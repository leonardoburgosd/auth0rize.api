namespace Auth0rize.Application.DTOs.Responses;

public sealed class SessionResponse
{
    public Guid Id { get; init; }
    public long UserId { get; init; }
    public long ApplicationId { get; init; }
    public string IpAddress { get; init; } = string.Empty;
    public string UserAgent { get; init; } = string.Empty;
    public DateTime CreatedDate { get; init; }
    public DateTime LastActivityDate { get; init; }
    public DateTime ExpirationDate { get; init; }
    public bool IsActive { get; init; }
}
