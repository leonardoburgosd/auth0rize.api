namespace Auth0rize.Domain.Entities;

public class SecurityToken
{
    public Guid Id { get; set; }
    public long UserId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public string TokenType { get; set; } = string.Empty;
    public DateTime ExpirationDate { get; set; }
    public DateTime? UsedDate { get; set; }
    public int Attempts { get; set; }
}
