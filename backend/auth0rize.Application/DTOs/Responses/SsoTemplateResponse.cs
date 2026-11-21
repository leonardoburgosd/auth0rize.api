namespace Auth0rize.Application.DTOs.Responses;

public sealed class SsoTemplateResponse
{
    public long Id { get; init; }
    public long SsoPageId { get; init; }
    public long? ParentTemplateId { get; init; }
    public string Name { get; init; } = string.Empty;
    public int Version { get; init; }
    public string HtmlTemplate { get; init; } = string.Empty;
    public string CssTemplate { get; init; } = string.Empty;
    public bool IsDefault { get; init; }
    public bool IsActive { get; init; }
    public DateTime RegistrationDate { get; init; }
}
