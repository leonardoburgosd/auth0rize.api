namespace Auth0rize.Domain.Entities;

public class SystemConfiguration
{
    public int Id { get; set; }
    public bool IsInitialized { get; set; }
    public DateTime? InitializationDate { get; set; }
    public long? SystemOwnerId { get; set; }
    public bool RequireOwnerMfa { get; set; }
    public bool RequireEmailConfirmation { get; set; }
}
