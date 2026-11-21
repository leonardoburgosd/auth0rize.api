namespace Auth0rize.Domain.Entities;

public class Application
{
    public long Id { get; set; }
    public Guid Code { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public string ClientSecretHash { get; set; } = string.Empty;
    public bool IsConfidential { get; set; }
    public bool IsActive { get; set; }
    public bool IsDeleted { get; set; }
}
