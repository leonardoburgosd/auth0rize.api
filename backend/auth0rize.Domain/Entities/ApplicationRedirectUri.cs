namespace Auth0rize.Domain.Entities;

public class ApplicationRedirectUri
{
    public long Id { get; set; }
    public long ApplicationId { get; set; }
    public string RedirectUri { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}
