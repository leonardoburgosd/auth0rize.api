namespace Auth0rize.Application.DTOs.Responses;

public sealed class PermissionResponse
{
    public short Id { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Resource { get; init; } = string.Empty;
    public string Action { get; init; } = string.Empty;
}
