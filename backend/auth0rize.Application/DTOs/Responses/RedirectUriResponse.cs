namespace Auth0rize.Application.DTOs.Responses;

public sealed class RedirectUriResponse
{
    public long Id { get; init; }
    public long ApplicationId { get; init; }
    public string RedirectUri { get; init; } = string.Empty;
    public bool IsActive { get; init; }
}
