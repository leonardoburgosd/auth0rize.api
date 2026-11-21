using System.ComponentModel.DataAnnotations;

namespace Auth0rize.Application.DTOs.Requests;

public sealed class UpdateRoleRequest
{
    [Required]
    [StringLength(100)]
    public string Name { get; init; } = string.Empty;

    public List<short>? PermissionIds { get; init; }
}
