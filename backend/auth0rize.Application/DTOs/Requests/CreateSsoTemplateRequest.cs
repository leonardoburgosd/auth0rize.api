using System.ComponentModel.DataAnnotations;

namespace Auth0rize.Application.DTOs.Requests;

public sealed class CreateSsoTemplateRequest
{
    [Required]
    public long SsoPageId { get; init; }

    public long? ParentTemplateId { get; init; }

    [Required]
    [StringLength(100)]
    public string Name { get; init; } = string.Empty;

    [Required]
    public string HtmlTemplate { get; init; } = string.Empty;

    public string? CssTemplate { get; init; }

    public bool IsDefault { get; init; }

    public bool IsActive { get; init; } = true;
}
