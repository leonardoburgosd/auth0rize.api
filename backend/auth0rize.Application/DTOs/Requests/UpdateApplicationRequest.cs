using System.ComponentModel.DataAnnotations;

namespace Auth0rize.Application.DTOs.Requests;

public sealed class UpdateApplicationRequest
{
    [Required]
    [StringLength(200)]
    public string Name { get; init; } = string.Empty;

    [Required]
    [StringLength(500)]
    public string Description { get; init; } = string.Empty;

    public string? ClientSecret { get; init; }

    public bool IsConfidential { get; init; } = true;

    public bool IsActive { get; init; } = true;
}
