using System.ComponentModel.DataAnnotations;

namespace Auth0rize.Application.DTOs.Requests;

public sealed class AcceptTransferRequest
{
    [Required]
    public Guid TransferId { get; init; }

    [Required]
    public long UserId { get; init; }
}
