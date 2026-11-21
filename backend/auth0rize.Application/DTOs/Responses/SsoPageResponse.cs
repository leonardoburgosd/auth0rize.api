namespace Auth0rize.Application.DTOs.Responses;

public sealed class SsoPageResponse
{
    public long Id { get; init; }
    public long DomainId { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string PageType { get; init; } = string.Empty;
    public string DomainName { get; init; } = string.Empty;
    public string? DomainLogoUrl { get; init; }
    public bool IsActive { get; init; }
    public DateTime RegistrationDate { get; init; }
}
