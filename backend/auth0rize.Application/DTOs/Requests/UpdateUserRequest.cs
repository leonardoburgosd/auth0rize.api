using System.ComponentModel.DataAnnotations;

namespace Auth0rize.Application.DTOs.Requests;

public sealed class UpdateUserRequest
{
    [Required]
    [EmailAddress]
    public string Email { get; init; } = string.Empty;

    [Required]
    [StringLength(50, MinimumLength = 3)]
    public string UserName { get; init; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string FirstName { get; init; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string LastName { get; init; } = string.Empty;

    public bool IsActive { get; init; } = true;

    /// <summary>
    /// Permite cambiar el rango del usuario. Si se omite, el rango no se modifica.
    /// </summary>
    [Range(1, short.MaxValue)]
    public short? UserTypeId { get; init; }

    /// <summary>
    /// Si se envía, reemplaza las aplicaciones a las que el usuario puede autenticarse.
    /// Si se omite, las asignaciones actuales no cambian.
    /// </summary>
    public IReadOnlyList<long>? ApplicationIds { get; init; }
}
