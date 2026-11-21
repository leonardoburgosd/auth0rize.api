using System.ComponentModel.DataAnnotations;

namespace Auth0rize.Application.DTOs.Requests;

public sealed class AuthorizeRequest
{
    [Required]
    public string ResponseType { get; init; } = string.Empty;

    [Required]
    public string ClientId { get; init; } = string.Empty;

    [Required]
    public string RedirectUri { get; init; } = string.Empty;

    public string? Scope { get; init; }

    public string? State { get; init; }

    public string? CodeChallenge { get; init; }

    public string? CodeChallengeMethod { get; init; }

    public long? UserId { get; init; }
}
