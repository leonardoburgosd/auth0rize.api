namespace Auth0rize.Application.DTOs.Responses;

public sealed class ScopeResponse
{
    public short Id { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public bool IsSystemScope { get; init; }
}
