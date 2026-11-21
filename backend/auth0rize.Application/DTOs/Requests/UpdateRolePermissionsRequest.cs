namespace Auth0rize.Application.DTOs.Requests;

public sealed class UpdateRolePermissionsRequest
{
    public List<short>? PermissionIds { get; init; }
}
