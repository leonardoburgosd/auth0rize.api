using System.ComponentModel.DataAnnotations;

namespace Auth0rize.Application.DTOs.Requests;

public sealed class MfaSetupRequest
{
    [Required]
    public long UserId { get; init; }

    [Required]
    [StringLength(20)]
    public string MfaType { get; init; } = "TOTP";

    public string? Issuer { get; init; }
}
