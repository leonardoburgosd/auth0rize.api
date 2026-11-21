using System.ComponentModel.DataAnnotations;

namespace Auth0rize.Application.DTOs.Requests;

public sealed class SetupInitializeRequest
{
    [Required]
    [EmailAddress]
    public string OwnerEmail { get; init; } = string.Empty;

    [Required]
    [StringLength(50, MinimumLength = 3)]
    public string OwnerUserName { get; init; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 8)]
    public string OwnerPassword { get; init; } = string.Empty;

    [Required]
    [Compare(nameof(OwnerPassword))]
    public string OwnerConfirmPassword { get; init; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string OwnerFirstName { get; init; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string OwnerLastName { get; init; } = string.Empty;

    public bool RequireOwnerMfa { get; init; } = true;

    public bool RequireEmailConfirmation { get; init; } = true;
}
