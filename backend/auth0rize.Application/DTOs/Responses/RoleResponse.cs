namespace Auth0rize.Application.DTOs.Responses;

public sealed class RoleResponse
{
    public short Id { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Scope { get; init; } = string.Empty;
    public bool IsSystemRole { get; init; }
    public bool IsActive { get; init; }
    public IReadOnlyList<PermissionResponse> Permissions { get; init; } = Array.Empty<PermissionResponse>();
}
