namespace Auth0rize.Domain.Entities;

public class UserSession
{
    public Guid Id { get; set; }
    public long UserId { get; set; }
    public long ApplicationId { get; set; }
    public string SessionTokenHash { get; set; } = string.Empty;
    public string RefreshTokenHash { get; set; } = string.Empty;
    public string IpAddress { get; set; } = string.Empty;
    public string UserAgent { get; set; } = string.Empty;
    public DateTime CreatedDate { get; set; }
    public DateTime LastActivityDate { get; set; }
    public DateTime ExpirationDate { get; set; }
    public DateTime? RevokedDate { get; set; }
    public bool IsActive { get; set; }
}
