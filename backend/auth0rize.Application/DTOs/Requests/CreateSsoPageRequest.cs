using System.ComponentModel.DataAnnotations;

namespace Auth0rize.Application.DTOs.Requests;

public sealed class CreateSsoPageRequest
{
    [Required]
    public long DomainId { get; init; }

    [Required]
    [StringLength(50)]
    public string Code { get; init; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string Name { get; init; } = string.Empty;

    [Required]
    [StringLength(20)]
    public string PageType { get; init; } = string.Empty;

    public bool IsActive { get; init; } = true;
}
