namespace Auth0rize.Domain.Entities;

public class UserCompany
{
    public long UserId { get; set; }
    public long CompanyId { get; set; }
    public short RoleId { get; set; }
    public string AccessLevel { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool IsDeleted { get; set; }
}
