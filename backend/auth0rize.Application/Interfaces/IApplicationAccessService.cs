namespace Auth0rize.Application.Interfaces;

public interface IApplicationAccessService
{
    /// <summary>Valida que el usuario pueda autenticarse en el client_id indicado.</summary>
    Task EnsureCanAuthenticateAsync(long userId, string clientId, CancellationToken cancellationToken = default);

    Task<bool> CanAuthenticateAsync(long userId, string clientId, CancellationToken cancellationToken = default);

    /// <summary>Aplicaciones que el usuario administra (vacío si no administra ninguna).</summary>
    Task<IReadOnlyList<long>> GetManagedApplicationIdsAsync(long userId, CancellationToken cancellationToken = default);

    /// <summary>Aplicaciones disponibles para asignar: todas para superadmin, las administradas para el resto.</summary>
    Task<IReadOnlyList<long>> GetAssignableApplicationIdsAsync(long userId, CancellationToken cancellationToken = default);

    Task<bool> IsSuperAdminAsync(long userId, CancellationToken cancellationToken = default);

    Task<bool> IsPanelUserAsync(long userId, CancellationToken cancellationToken = default);
}
