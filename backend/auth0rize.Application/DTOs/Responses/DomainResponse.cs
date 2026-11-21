namespace Auth0rize.Application.DTOs.Responses;

public sealed class DomainResponse
{
    public long Id { get; init; }
    public Guid Code { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string EmailDomain { get; init; } = string.Empty;
    public string? LogoUrl { get; init; }
    public bool IsActive { get; init; }
    public DateTime RegistrationDate { get; init; }
}
