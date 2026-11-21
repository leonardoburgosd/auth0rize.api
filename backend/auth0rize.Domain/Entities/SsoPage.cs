namespace Auth0rize.Domain.Entities;

public class SsoPage
{
    public long Id { get; set; }
    public long DomainId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string PageType { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool IsDeleted { get; set; }
}
