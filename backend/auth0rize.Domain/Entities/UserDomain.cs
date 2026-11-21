namespace Auth0rize.Domain.Entities;

public class UserDomain
{
    public long UserId { get; set; }
    public long DomainId { get; set; }
    public short RoleId { get; set; }
    public bool IsActive { get; set; }
    public bool IsDeleted { get; set; }
}
