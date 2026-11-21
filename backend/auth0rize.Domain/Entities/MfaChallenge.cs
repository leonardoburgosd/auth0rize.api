namespace Auth0rize.Domain.Entities;

public class MfaChallenge
{
    public Guid Id { get; set; }
    public long UserId { get; set; }
    public long UserMfaId { get; set; }
    public string CodeHash { get; set; } = string.Empty;
    public DateTime ExpirationDate { get; set; }
    public int Attempts { get; set; }
    public DateTime? UsedDate { get; set; }
}
