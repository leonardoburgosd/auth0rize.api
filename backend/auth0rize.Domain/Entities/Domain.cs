namespace Auth0rize.Domain.Entities;

public class Domain
{
    public long Id { get; set; }
    public Guid Code { get; set; }
    public string Name { get; set; } = string.Empty;
    public string EmailDomain { get; set; } = string.Empty;
    public string LogoUrl { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool IsDeleted { get; set; }
}
