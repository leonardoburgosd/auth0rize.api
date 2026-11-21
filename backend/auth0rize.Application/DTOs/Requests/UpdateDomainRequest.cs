using System.ComponentModel.DataAnnotations;

namespace Auth0rize.Application.DTOs.Requests;

public sealed class UpdateDomainRequest
{
    [Required]
    [StringLength(200)]
    public string Name { get; init; } = string.Empty;

    [Required]
    [StringLength(500)]
    public string Description { get; init; } = string.Empty;

    [Required]
    [StringLength(255)]
    public string EmailDomain { get; init; } = string.Empty;

    [StringLength(800_000)]
    public string? LogoUrl { get; init; }

    public bool IsActive { get; init; } = true;
}
