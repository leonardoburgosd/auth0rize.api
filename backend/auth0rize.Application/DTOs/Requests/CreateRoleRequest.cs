using System.ComponentModel.DataAnnotations;

namespace Auth0rize.Application.DTOs.Requests;

public sealed class CreateRoleRequest
{
    [Required]
    [StringLength(50)]
    public string Code { get; init; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string Name { get; init; } = string.Empty;

    [Required]
    [StringLength(20)]
    public string Scope { get; init; } = string.Empty;

    public List<short>? PermissionIds { get; init; }
}
