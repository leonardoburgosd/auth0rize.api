namespace Auth0rize.Domain.Entities;

public class Company
{
    public long Id { get; set; }
    public Guid Code { get; set; }
    public long DomainId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool IsDeleted { get; set; }
}
