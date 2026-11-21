namespace Auth0rize.Domain.Entities;

public class UserType
{
    public short Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsSystemType { get; set; }
    public bool IsActive { get; set; }
}
