using System.ComponentModel.DataAnnotations;

namespace Auth0rize.Application.DTOs.Requests;

public sealed class CreateTransferRequest
{
    [Required]
    public long FromUserId { get; init; }

    [Required]
    public long ToUserId { get; init; }

    [StringLength(500)]
    public string? Reason { get; init; }
}
