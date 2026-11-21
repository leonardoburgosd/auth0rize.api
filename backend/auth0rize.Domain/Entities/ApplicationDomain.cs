namespace Auth0rize.Domain.Entities;

public class ApplicationDomain
{
    public long ApplicationId { get; set; }
    public long DomainId { get; set; }
    public bool IsActive { get; set; }
}
