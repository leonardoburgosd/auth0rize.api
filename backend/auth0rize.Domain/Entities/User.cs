namespace Auth0rize.Domain.Entities;

public class User
{
    public long Id { get; set; }
    public short UserTypeId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool IsConfirmed { get; set; }
    public bool IsDoubleFactorActive { get; set; }
    public bool IsSystemOwner { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? LastLoginDate { get; set; }
    public DateTime RegistrationDate { get; set; }
    public string UserTypeCode { get; set; } = string.Empty;
    public string UserTypeName { get; set; } = string.Empty;
}
