using System.ComponentModel.DataAnnotations;

namespace Auth0rize.Application.DTOs.Requests;

public sealed class UpdateAdministratorRequest
{
    [Required]
    [StringLength(100)]
    public string FirstName { get; init; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string LastName { get; init; } = string.Empty;

    public short? RoleId { get; init; }

    public List<long>? DomainIds { get; init; }

    public List<long>? CompanyIds { get; init; }
}
