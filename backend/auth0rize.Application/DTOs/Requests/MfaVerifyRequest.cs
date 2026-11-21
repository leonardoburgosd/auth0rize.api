using System.ComponentModel.DataAnnotations;

namespace Auth0rize.Application.DTOs.Requests;

public sealed class MfaVerifyRequest
{
    [Required]
    public long UserId { get; init; }

    [Required]
    [StringLength(10)]
    public string Code { get; init; } = string.Empty;

    [Required]
    public Guid ChallengeId { get; init; }
}
