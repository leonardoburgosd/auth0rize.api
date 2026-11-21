using System.ComponentModel.DataAnnotations;

namespace Auth0rize.Application.DTOs.Requests;

public sealed class CreateApplicationRequest
{
    [Required]
    [StringLength(200)]
    public string Name { get; init; } = string.Empty;

    [Required]
    [StringLength(500)]
    public string Description { get; init; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string ClientId { get; init; } = string.Empty;

    [Required]
    [StringLength(200)]
    public string ClientSecret { get; init; } = string.Empty;

    public bool IsConfidential { get; init; } = true;

    public bool IsActive { get; init; } = true;

    public List<string>? RedirectUris { get; init; }

    public List<short>? ScopeIds { get; init; }

    public List<long>? DomainIds { get; init; }

    public List<long>? CompanyIds { get; init; }
}
