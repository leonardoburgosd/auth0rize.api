namespace Auth0rize.Application.DTOs.Responses;

public sealed class UserApplicationResponse
{
    public long ApplicationId { get; init; }
    public string ApplicationName { get; init; } = string.Empty;
    public string ClientId { get; init; } = string.Empty;
    public string AccessLevel { get; init; } = "FULL";
    public bool IsAdmin { get; init; }
    public bool IsActive { get; init; }
}
