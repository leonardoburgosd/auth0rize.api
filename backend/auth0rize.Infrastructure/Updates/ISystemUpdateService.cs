namespace Auth0rize.Infrastructure.Updates;

public interface ISystemUpdateService
{
    /// <summary>Estado de la instalación; con <paramref name="refresh"/> consulta GitHub de inmediato.</summary>
    Task<SystemUpdateStatusResponse> GetStatusAsync(bool refresh, CancellationToken cancellationToken);

    /// <summary>Comprobación forzada (también la usa el proceso en segundo plano).</summary>
    Task<SystemUpdateStatusResponse> CheckAsync(CancellationToken cancellationToken);

    /// <summary>Descarga el paquete completo de la nueva versión y lo deja listo para aplicar.</summary>
    Task<SystemUpdateStatusResponse> DownloadAsync(CancellationToken cancellationToken);

    /// <summary>Aplica la actualización descargada según el modo configurado.</summary>
    Task<SystemUpdateApplyResponse> ApplyAsync(CancellationToken cancellationToken);

    /// <summary>Descarta la descarga pendiente y vuelve al aviso de nueva versión.</summary>
    Task<SystemUpdateStatusResponse> CancelAsync(CancellationToken cancellationToken);
}
