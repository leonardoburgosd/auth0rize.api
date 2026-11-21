using System.ComponentModel.DataAnnotations;

namespace Auth0rize.Application.DTOs.Requests;

public sealed record LoginRequest
{
    [Required]
    public string EmailOrUserName { get; init; } = string.Empty;

    [Required]
    public string Password { get; init; } = string.Empty;

    [Required]
    public string ClientId { get; init; } = string.Empty;

    public string? RedirectUri { get; init; }

    public string? Scope { get; init; }

    public string? State { get; init; }

    public string? IpAddress { get; init; }

    public string? UserAgent { get; init; }
}
