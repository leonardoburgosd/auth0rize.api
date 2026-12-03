namespace Auth0rize.Infrastructure.Updates;

/// <summary>Commit de GitHub que forma parte de la actualización pendiente.</summary>
public sealed class SystemUpdateCommitResponse
{
    public string Sha { get; init; } = string.Empty;
    public string ShortSha { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public string AuthorName { get; init; } = string.Empty;
    public DateTimeOffset? CommittedAt { get; init; }
}

/// <summary>Archivo modificado entre la versión instalada y la publicada.</summary>
public sealed class SystemUpdateFileResponse
{
    public string FileName { get; init; } = string.Empty;
    public string ChangeType { get; init; } = string.Empty;
    public int Additions { get; init; }
    public int Deletions { get; init; }
}

/// <summary>Estado completo que consume el panel de administración.</summary>
public sealed class SystemUpdateStatusResponse
{
    public bool Enabled { get; init; }
    public string Repository { get; init; } = string.Empty;
    public string Branch { get; init; } = string.Empty;

    /// <summary>Versión instalada (commit corto) o <c>null</c> si aún no se conoce.</summary>
    public string? CurrentVersion { get; init; }

    /// <summary>Última versión publicada (commit corto) o <c>null</c> si no se pudo consultar.</summary>
    public string? LatestVersion { get; init; }

    public bool UpdateAvailable { get; init; }

    /// <summary><c>Idle</c>, <c>UpToDate</c>, <c>Available</c>, <c>Downloading</c>, <c>Ready</c>, <c>Applying</c>, <c>Applied</c> o <c>Failed</c>.</summary>
    public string Stage { get; init; } = nameof(UpdateStage.Idle);

    public SystemUpdateCommitResponse? LatestCommit { get; init; }
    public int PendingCommits { get; init; }
    public int PendingFiles { get; init; }
    public IReadOnlyList<SystemUpdateFileResponse> Files { get; init; } = Array.Empty<SystemUpdateFileResponse>();
    public IReadOnlyList<SystemUpdateCommitResponse> Commits { get; init; } = Array.Empty<SystemUpdateCommitResponse>();
    public bool MigrationsPending { get; init; }
    public IReadOnlyList<string> Migrations { get; init; } = Array.Empty<string>();

    /// <summary>Tamaño del paquete descargado y carpeta con el código completo de la nueva versión.</summary>
    public long? StagedSizeBytes { get; init; }
    public int StagedFileCount { get; init; }
    public string? StagedPath { get; init; }

    /// <summary>Modo de aplicación configurado: <c>Manual</c>, <c>Command</c> o <c>DeployHook</c>.</summary>
    public string DeploymentMode { get; init; } = nameof(UpdateDeploymentMode.Manual);

    /// <summary>Comandos que aplican la actualización cuando el modo es manual.</summary>
    public string? Instructions { get; init; }

    public string? Error { get; init; }
    public DateTimeOffset? CheckedAt { get; init; }
    public DateTimeOffset? AppliedAt { get; init; }
    public bool CanDownload { get; init; }
    public bool CanApply { get; init; }
}

/// <summary>Resultado de pulsar "Iniciar actualización".</summary>
public sealed class SystemUpdateApplyResponse
{
    public bool Started { get; init; }
    public string Stage { get; init; } = nameof(UpdateStage.Idle);
    public string Message { get; init; } = string.Empty;

    /// <summary>Comandos a ejecutar cuando la instalación aplica las actualizaciones manualmente.</summary>
    public string? Instructions { get; init; }
}

/// <summary>
/// Estado persistido en <c>updates/state.json</c>. Se mantiene en disco para conservar el
/// aviso y la descarga entre reinicios del servicio.
/// </summary>
internal sealed class UpdateState
{
    public string? InstalledCommit { get; set; }
    public string? LatestCommit { get; set; }
    public string? LatestMessage { get; set; }
    public string? LatestAuthor { get; set; }
    public DateTimeOffset? LatestCommittedAt { get; set; }
    public DateTimeOffset? CheckedAt { get; set; }
    public string? Branch { get; set; }
    public int AheadBy { get; set; }
    public string? CompareKey { get; set; }
    public List<UpdateStateCommit> Commits { get; set; } = new();
    public List<UpdateStateFile> Files { get; set; } = new();
    public List<string> Migrations { get; set; } = new();
    public string Stage { get; set; } = nameof(UpdateStage.Idle);
    public string? StagedCommit { get; set; }
    public string? StagedPath { get; set; }
    public long? StagedSizeBytes { get; set; }
    public int StagedFileCount { get; set; }
    public string? Error { get; set; }
    public DateTimeOffset? AppliedAt { get; set; }
}

internal sealed class UpdateStateCommit
{
    public string Sha { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string AuthorName { get; set; } = string.Empty;
    public DateTimeOffset? CommittedAt { get; set; }
}

internal sealed class UpdateStateFile
{
    public string FileName { get; set; } = string.Empty;
    public string ChangeType { get; set; } = string.Empty;
    public int Additions { get; set; }
    public int Deletions { get; set; }
}
