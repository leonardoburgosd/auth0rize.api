using System.ComponentModel.DataAnnotations;

namespace Auth0rize.Application.DTOs.Requests;

public sealed class MfaDisableRequest
{
    [Required]
    public long UserId { get; init; }

    [Required]
    public long UserMfaId { get; init; }

    [Required]
    public string Password { get; init; } = string.Empty;

    [Required]
    [StringLength(10)]
    public string Code { get; init; } = string.Empty;
}
