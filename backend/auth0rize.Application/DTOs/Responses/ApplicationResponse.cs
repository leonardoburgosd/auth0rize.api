namespace Auth0rize.Application.DTOs.Responses;

public sealed class ApplicationResponse
{
    public long Id { get; init; }
    public Guid Code { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string ClientId { get; init; } = string.Empty;
    public bool IsConfidential { get; init; }
    public bool IsActive { get; init; }
    public DateTime RegistrationDate { get; init; }
    public IReadOnlyList<RedirectUriResponse> RedirectUris { get; init; } = Array.Empty<RedirectUriResponse>();
    public IReadOnlyList<ScopeResponse> Scopes { get; init; } = Array.Empty<ScopeResponse>();
}
