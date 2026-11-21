using System.ComponentModel.DataAnnotations;

namespace Auth0rize.Application.DTOs.Requests;

public sealed class MfaConfirmRequest
{
    [Required]
    public long UserId { get; init; }

    [Required]
    public long UserMfaId { get; init; }

    [Required]
    [StringLength(10)]
    public string Code { get; init; } = string.Empty;
}
