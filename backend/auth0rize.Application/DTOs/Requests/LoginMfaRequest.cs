using System.ComponentModel.DataAnnotations;

namespace Auth0rize.Application.DTOs.Requests;

public sealed class LoginMfaRequest
{
    [Required]
    public Guid ChallengeId { get; init; }

    [Required]
    [StringLength(10)]
    public string Code { get; init; } = string.Empty;

    [Required]
    public string ClientId { get; init; } = string.Empty;

    public string? IpAddress { get; init; }

    public string? UserAgent { get; init; }
}
