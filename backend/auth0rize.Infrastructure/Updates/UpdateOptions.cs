namespace Auth0rize.Infrastructure.Updates;

/// <summary>
/// Configuración del aviso de nuevas versiones y de la aplicación de la actualización.
/// Todos los valores se pueden sobrescribir con variables de entorno
/// (por ejemplo <c>Updates__Branch</c> o <c>Updates__Deployment__Mode</c>).
/// </summary>
public sealed class UpdateOptions
{
    public const string SectionName = "Updates";

    /// <summary>Activa la comprobación de nuevas versiones publicadas en GitHub.</summary>
    public bool Enabled { get; set; }

    /// <summary>Repositorio de GitHub en formato "propietario/repositorio".</summary>
    public string Repository { get; set; } = "leonardoburgosd/auth0rize.api";

    /// <summary>Rama que se vigila. Vacío = <c>RENDER_GIT_BRANCH</c> o "main".</summary>
    public string Branch { get; set; } = string.Empty;

    /// <summary>Commit instalado. Vacío = se detecta con <c>RENDER_GIT_COMMIT</c>, el estado guardado o el primer arranque.</summary>
    public string CurrentVersion { get; set; } = string.Empty;

    /// <summary>Minutos entre comprobaciones automáticas (mínimo 5).</summary>
    public int PollIntervalMinutes { get; set; } = 15;

    /// <summary>Token de GitHub para repositorios privados o para subir el límite de peticiones.</summary>
    public string GitHubToken { get; set; } = string.Empty;

    /// <summary>Carpeta de estado y descargas, relativa al directorio de la aplicación o absoluta.</summary>
    public string StoragePath { get; set; } = "updates";

    public UpdateDeploymentOptions Deployment { get; set; } = new();
}

/// <summary>Cómo se aplica la actualización cuando un administrador pulsa el botón.</summary>
public sealed class UpdateDeploymentOptions
{
    /// <summary><c>Manual</c> muestra los comandos, <c>Command</c> los ejecuta y <c>DeployHook</c> llama al servicio de alojamiento.</summary>
    public string Mode { get; set; } = nameof(UpdateDeploymentMode.Manual);

    /// <summary>Comando que aplica la actualización (modo <c>Command</c>), por ejemplo "git pull &amp;&amp; docker compose up -d --build".</summary>
    public string Command { get; set; } = string.Empty;

    /// <summary>Directorio donde se ejecuta el comando. Vacío = directorio de la aplicación.</summary>
    public string WorkingDirectory { get; set; } = string.Empty;

    /// <summary>Deploy Hook del servicio de alojamiento (modo <c>DeployHook</c>), por ejemplo el de Render.</summary>
    public string DeployHookUrl { get; set; } = string.Empty;

    /// <summary>Tiempo máximo del comando antes de cancelarlo.</summary>
    public int TimeoutSeconds { get; set; } = 900;
}

public enum UpdateDeploymentMode
{
    Manual,
    Command,
    DeployHook
}

/// <summary>Estados que atraviesa una actualización.</summary>
public enum UpdateStage
{
    Idle,
    UpToDate,
    Available,
    Downloading,
    Ready,
    Applying,
    Applied,
    Failed
}
