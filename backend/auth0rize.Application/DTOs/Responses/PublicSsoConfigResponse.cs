namespace Auth0rize.Application.DTOs.Responses;

/// <summary>
/// Diseño del SSO que consume el portal antes del login: aplicación, dominio y la
/// plantilla predeterminada de cada vista.
/// </summary>
public sealed class PublicSsoConfigResponse
{
    public long? ApplicationId { get; init; }
    public string ClientId { get; init; } = string.Empty;
    public string ApplicationName { get; init; } = string.Empty;
    public long? DomainId { get; init; }
    public string DomainName { get; init; } = string.Empty;
    public string? LogoUrl { get; init; }
    public IReadOnlyList<PublicSsoPageResponse> Pages { get; init; } = Array.Empty<PublicSsoPageResponse>();
}

public sealed class PublicSsoPageResponse
{
    public string PageType { get; init; } = string.Empty;
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public long TemplateId { get; init; }
    public string TemplateName { get; init; } = string.Empty;
    public int Version { get; init; }
    public string Html { get; init; } = string.Empty;
}
