namespace Auth0rize.Domain.Entities;

public class UserMfa
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public string MfaType { get; set; } = string.Empty;
    public string SecretEncrypted { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool IsVerified { get; set; }
}
