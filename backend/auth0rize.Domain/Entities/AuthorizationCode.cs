namespace Auth0rize.Domain.Entities;

public class AuthorizationCode
{
    public Guid Id { get; set; }
    public string CodeHash { get; set; } = string.Empty;
    public long UserId { get; set; }
    public long ApplicationId { get; set; }
    public string RedirectUri { get; set; } = string.Empty;
    public string? CodeChallenge { get; set; }
    public string? CodeChallengeMethod { get; set; }
    public string Scope { get; set; } = string.Empty;
    public DateTime ExpirationDate { get; set; }
    public DateTime? UsedDate { get; set; }
}
