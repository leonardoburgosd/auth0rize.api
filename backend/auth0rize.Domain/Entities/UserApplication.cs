namespace Auth0rize.Domain.Entities;

public class UserApplication
{
    public long UserId { get; set; }
    public long ApplicationId { get; set; }
    public string AccessLevel { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool IsDeleted { get; set; }
}
