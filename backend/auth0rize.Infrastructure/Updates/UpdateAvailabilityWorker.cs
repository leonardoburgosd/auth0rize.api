using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Auth0rize.Infrastructure.Updates;

/// <summary>
/// Comprueba periódicamente si hay una nueva versión publicada en GitHub, de modo que el
/// panel de administración muestre el aviso sin que nadie tenga que recargarlo.
/// </summary>
public sealed class UpdateAvailabilityWorker : BackgroundService
{
    private static readonly TimeSpan StartupDelay = TimeSpan.FromSeconds(45);

    private readonly ISystemUpdateService _updates;
    private readonly UpdateOptions _options;
    private readonly ILogger<UpdateAvailabilityWorker> _logger;

    public UpdateAvailabilityWorker(
        ISystemUpdateService updates,
        IOptions<UpdateOptions> options,
        ILogger<UpdateAvailabilityWorker> logger)
    {
        _updates = updates;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation("El aviso de nuevas versiones está deshabilitado (Updates__Enabled).");
            return;
        }

        var interval = TimeSpan.FromMinutes(Math.Max(5, _options.PollIntervalMinutes));

        try
        {
            // Deja terminar el arranque de la API (migraciones, modo demo, etc.).
            await Task.Delay(StartupDelay, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var status = await _updates.CheckAsync(stoppingToken);
                if (status.UpdateAvailable)
                {
                    _logger.LogInformation(
                        "Nueva versión disponible en {Branch}: {Version}.",
                        status.Branch,
                        status.LatestVersion ?? "desconocida");
                }
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "No se pudo comprobar si hay una nueva versión.");
            }

            try
            {
                await Task.Delay(interval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }
}
