namespace Auth0rize.Domain.Entities;

public class RefreshToken
{
    public Guid Id { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public long UserId { get; set; }
    public long ApplicationId { get; set; }
    public Guid? SessionId { get; set; }
    public string Scope { get; set; } = string.Empty;
    public DateTime ExpirationDate { get; set; }
    public DateTime? RevokedDate { get; set; }
    public Guid? ReplacedByTokenId { get; set; }
}
