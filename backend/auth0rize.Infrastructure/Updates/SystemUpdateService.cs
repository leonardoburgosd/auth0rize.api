using System.Diagnostics;
using System.Formats.Tar;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Auth0rize.Infrastructure.Updates;

/// <summary>
/// Comprueba las versiones publicadas en GitHub, descarga el paquete completo de cambios y
/// aplica la actualización con el modo configurado. El estado vive en
/// <c>updates/state.json</c> para sobrevivir a los reinicios del servicio.
/// </summary>
public sealed class SystemUpdateService : ISystemUpdateService, IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    private const string RenderCommitVariable = "RENDER_GIT_COMMIT";
    private const string RenderBranchVariable = "RENDER_GIT_BRANCH";

    private readonly IUpdateSourceClient _source;
    private readonly UpdateOptions _options;
    private readonly ILogger<SystemUpdateService> _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly string _root;

    public SystemUpdateService(
        IUpdateSourceClient source,
        IOptions<UpdateOptions> options,
        ILogger<SystemUpdateService> logger)
    {
        _source = source;
        _options = options.Value;
        _logger = logger;
        _root = Path.IsPathRooted(_options.StoragePath)
            ? _options.StoragePath
            : Path.Combine(AppContext.BaseDirectory, _options.StoragePath);
    }

    private string StateFile => Path.Combine(_root, "state.json");

    public async Task<SystemUpdateStatusResponse> GetStatusAsync(bool refresh, CancellationToken cancellationToken)
    {
        if (!_options.Enabled) return BuildDisabledStatus();

        await _gate.WaitAsync(cancellationToken);
        try
        {
            var state = ReadState();
            if (refresh || IsStale(state))
            {
                await CheckCoreAsync(state, cancellationToken);
                WriteState(state);
            }

            return Build(state);
        }
        finally
        {
            _gate.Release();
        }
    }

    public Task<SystemUpdateStatusResponse> CheckAsync(CancellationToken cancellationToken)
        => GetStatusAsync(refresh: true, cancellationToken);

    public async Task<SystemUpdateStatusResponse> DownloadAsync(CancellationToken cancellationToken)
    {
        if (!_options.Enabled)
            throw new InvalidOperationException("Las actualizaciones están deshabilitadas en este servidor.");

        await _gate.WaitAsync(cancellationToken);
        try
        {
            var state = ReadState();
            await CheckCoreAsync(state, cancellationToken);

            var sha = state.LatestCommit;
            if (string.IsNullOrWhiteSpace(sha))
                throw new InvalidOperationException("No se pudo determinar la última versión publicada en GitHub.");

            if (SameCommit(ResolveInstalled(state), sha))
                throw new InvalidOperationException("La versión instalada ya está actualizada.");

            var releaseDirectory = Path.Combine(_root, "releases", sha);
            var sourceDirectory = Path.Combine(releaseDirectory, "src");
            var archivePath = Path.Combine(releaseDirectory, "release.tar.gz");

            state.Stage = nameof(UpdateStage.Downloading);
            state.Error = null;
            WriteState(state);

            try
            {
                if (Directory.Exists(releaseDirectory)) Directory.Delete(releaseDirectory, true);
                Directory.CreateDirectory(sourceDirectory);

                var download = await _source.DownloadArchiveAsync(
                    _options.Repository, sha, archivePath, cancellationToken);
                if (!download.Success)
                    throw new InvalidOperationException(download.Error ?? "No se pudo descargar el paquete de la actualización.");

                var fileCount = await ExtractArchiveAsync(archivePath, sourceDirectory, cancellationToken);
                if (fileCount == 0)
                    throw new InvalidOperationException("El paquete descargado no contiene archivos legibles.");

                state.Stage = nameof(UpdateStage.Ready);
                state.StagedCommit = sha;
                state.StagedPath = sourceDirectory;
                state.StagedSizeBytes = new FileInfo(archivePath).Length;
                state.StagedFileCount = fileCount;
                state.Error = null;

                _logger.LogInformation(
                    "Versión {Version} descargada ({Files} archivos) en {Path}.",
                    ShortSha(sha), fileCount, sourceDirectory);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                state.Stage = nameof(UpdateStage.Failed);
                state.Error = ex.Message;
                _logger.LogWarning(ex, "No se pudo descargar la versión {Version}.", ShortSha(sha));
            }

            WriteState(state);
            return Build(state);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<SystemUpdateApplyResponse> ApplyAsync(CancellationToken cancellationToken)
    {
        if (!_options.Enabled)
            throw new InvalidOperationException("Las actualizaciones están deshabilitadas en este servidor.");

        await _gate.WaitAsync(cancellationToken);
        try
        {
            var state = ReadState();

            if (state.Stage != nameof(UpdateStage.Ready) ||
                string.IsNullOrWhiteSpace(state.StagedCommit) ||
                string.IsNullOrWhiteSpace(state.StagedPath))
            {
                throw new InvalidOperationException("Primero descarga la actualización disponible.");
            }

            if (!SameCommit(state.StagedCommit, state.LatestCommit))
                throw new InvalidOperationException("Hay una versión más reciente publicada. Vuelve a descargar la actualización.");

            var mode = ResolveMode();
            var sha = state.StagedCommit;
            var instructions = BuildManualInstructions(state);

            if (mode == UpdateDeploymentMode.Manual)
            {
                return new SystemUpdateApplyResponse
                {
                    Started = false,
                    Stage = state.Stage,
                    Message = "Esta instalación aplica las actualizaciones manualmente: ejecuta los comandos en el servidor.",
                    Instructions = instructions
                };
            }

            state.Stage = nameof(UpdateStage.Applying);
            state.Error = null;
            WriteState(state);

            try
            {
                if (mode == UpdateDeploymentMode.DeployHook)
                {
                    if (string.IsNullOrWhiteSpace(_options.Deployment.DeployHookUrl))
                        throw new InvalidOperationException(
                            "Configura Updates__Deployment__DeployHookUrl para iniciar el despliegue desde el panel.");

                    var hook = await _source.TriggerDeployHookAsync(
                        _options.Deployment.DeployHookUrl, cancellationToken);
                    if (!hook.Success)
                        throw new InvalidOperationException(hook.Error ?? "El servicio de despliegue rechazó la solicitud.");

                    state.AppliedAt = DateTimeOffset.UtcNow;
                    WriteState(state);

                    _logger.LogInformation("Despliegue de {Version} solicitado al servicio de alojamiento.", ShortSha(sha));

                    return new SystemUpdateApplyResponse
                    {
                        Started = true,
                        Stage = state.Stage,
                        Message = "Despliegue solicitado. El servicio reconstruirá la aplicación con la nueva versión.",
                        Instructions = null
                    };
                }

                if (string.IsNullOrWhiteSpace(_options.Deployment.Command))
                    throw new InvalidOperationException(
                        "Configura Updates__Deployment__Command para aplicar la actualización desde el panel.");

                var result = await RunCommandAsync(_options.Deployment.Command, cancellationToken);
                if (!result.Success) throw new InvalidOperationException(result.Error);

                state.Stage = nameof(UpdateStage.Applied);
                state.InstalledCommit = sha;
                state.AppliedAt = DateTimeOffset.UtcNow;
                state.StagedCommit = null;
                state.StagedPath = null;
                state.StagedSizeBytes = null;
                state.StagedFileCount = 0;
                WriteState(state);

                _logger.LogInformation("Actualización {Version} aplicada.", ShortSha(sha));

                return new SystemUpdateApplyResponse
                {
                    Started = true,
                    Stage = state.Stage,
                    Message = "Actualización aplicada. El servicio se está reiniciando.",
                    Instructions = null
                };
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                state.Stage = nameof(UpdateStage.Ready);
                state.Error = ex.Message;
                WriteState(state);

                _logger.LogWarning(ex, "No se pudo aplicar la versión {Version}.", ShortSha(sha));
                throw new InvalidOperationException(ex.Message, ex);
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<SystemUpdateStatusResponse> CancelAsync(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var state = ReadState();
            if (state.Stage == nameof(UpdateStage.Ready))
            {
                state.Stage = nameof(UpdateStage.Available);
                state.StagedCommit = null;
                state.StagedPath = null;
                state.StagedSizeBytes = null;
                state.StagedFileCount = 0;
                state.Error = null;
                WriteState(state);
            }

            return Build(state);
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Dispose() => _gate.Dispose();

    private async Task CheckCoreAsync(UpdateState state, CancellationToken cancellationToken)
    {
        var branch = ResolveBranch();
        var latest = await _source.GetLatestCommitAsync(_options.Repository, branch, cancellationToken);

        state.CheckedAt = DateTimeOffset.UtcNow;
        state.Branch = branch;

        if (latest is null)
        {
            state.Error = "No se pudo consultar GitHub. Revisa la conexión, el repositorio o el token configurado.";
            if (state.Stage is not (nameof(UpdateStage.Ready) or nameof(UpdateStage.Applying) or nameof(UpdateStage.Applied)))
            {
                state.Stage = nameof(UpdateStage.Idle);
            }

            return;
        }

        state.Error = null;
        state.LatestCommit = latest.Sha;
        state.LatestMessage = latest.Message;
        state.LatestAuthor = latest.AuthorName;
        state.LatestCommittedAt = latest.CommittedAt;

        var installed = ResolveInstalled(state);
        if (string.IsNullOrWhiteSpace(installed))
        {
            // Primera ejecución sin versión marcada: se toma la última publicada como base,
            // así solo se avisa de los cambios posteriores.
            state.InstalledCommit = latest.Sha;
            installed = latest.Sha;
            _logger.LogInformation(
                "Versión instalada registrada en {Version} (primera comprobación).",
                ShortSha(latest.Sha));
        }

        if (SameCommit(installed, latest.Sha))
        {
            state.AheadBy = 0;
            state.CompareKey = null;
            state.Commits.Clear();
            state.Files.Clear();
            state.Migrations.Clear();

            if (state.Stage is not (nameof(UpdateStage.Ready) or nameof(UpdateStage.Applying)))
            {
                state.Stage = nameof(UpdateStage.UpToDate);
                state.StagedCommit = null;
                state.StagedPath = null;
                state.StagedSizeBytes = null;
                state.StagedFileCount = 0;
            }

            return;
        }

        var compareKey = $"{installed}..{latest.Sha}";
        if (!string.Equals(state.CompareKey, compareKey, StringComparison.Ordinal))
        {
            var comparison = await _source.CompareAsync(_options.Repository, installed, latest.Sha, cancellationToken);

            state.CompareKey = compareKey;
            state.AheadBy = comparison?.AheadBy ?? 0;
            state.Commits = comparison?.Commits
                .Select(commit => new UpdateStateCommit
                {
                    Sha = commit.Sha,
                    Message = commit.Message,
                    AuthorName = commit.AuthorName,
                    CommittedAt = commit.CommittedAt
                })
                .ToList() ?? new List<UpdateStateCommit>();
            state.Files = comparison?.Files
                .Select(file => new UpdateStateFile
                {
                    FileName = file.FileName,
                    ChangeType = file.Status ?? "modified",
                    Additions = file.Additions,
                    Deletions = file.Deletions
                })
                .ToList() ?? new List<UpdateStateFile>();
            state.Migrations = state.Files
                .Where(file => file.FileName.Contains("sql/migrations/", StringComparison.OrdinalIgnoreCase) &&
                               !string.Equals(file.ChangeType, "removed", StringComparison.OrdinalIgnoreCase))
                .Select(file => Path.GetFileName(file.FileName))
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        if (state.Stage is not (nameof(UpdateStage.Ready) or nameof(UpdateStage.Applying)))
        {
            state.Stage = nameof(UpdateStage.Available);
        }
    }

    private SystemUpdateStatusResponse Build(UpdateState state)
    {
        var branch = string.IsNullOrWhiteSpace(state.Branch) ? ResolveBranch() : state.Branch;
        var installed = ResolveInstalled(state);
        var latest = state.LatestCommit;
        var updateAvailable = !string.IsNullOrWhiteSpace(latest) && !SameCommit(installed, latest);

        var stage = string.IsNullOrWhiteSpace(state.Stage) ? nameof(UpdateStage.Idle) : state.Stage;
        var stagedMatchesLatest = updateAvailable && SameCommit(state.StagedCommit, latest);
        if (string.Equals(stage, nameof(UpdateStage.Ready), StringComparison.Ordinal) && !stagedMatchesLatest)
        {
            // La descarga quedó de una versión anterior: se vuelve a ofrecer la descarga.
            stage = nameof(UpdateStage.Available);
        }

        var mode = ResolveMode();

        return new SystemUpdateStatusResponse
        {
            Enabled = _options.Enabled,
            Repository = _options.Repository,
            Branch = branch,
            CurrentVersion = ShortShaOrNull(installed),
            LatestVersion = ShortShaOrNull(latest),
            UpdateAvailable = updateAvailable,
            Stage = stage,
            LatestCommit = latest is null
                ? null
                : new SystemUpdateCommitResponse
                {
                    Sha = latest,
                    ShortSha = ShortSha(latest),
                    Message = state.LatestMessage ?? string.Empty,
                    AuthorName = state.LatestAuthor ?? string.Empty,
                    CommittedAt = state.LatestCommittedAt
                },
            PendingCommits = Math.Max(state.AheadBy, state.Commits.Count),
            PendingFiles = state.Files.Count,
            Files = state.Files
                .Select(file => new SystemUpdateFileResponse
                {
                    FileName = file.FileName,
                    ChangeType = file.ChangeType,
                    Additions = file.Additions,
                    Deletions = file.Deletions
                })
                .ToList(),
            Commits = state.Commits
                .Select(commit => new SystemUpdateCommitResponse
                {
                    Sha = commit.Sha,
                    ShortSha = ShortSha(commit.Sha),
                    Message = commit.Message,
                    AuthorName = commit.AuthorName,
                    CommittedAt = commit.CommittedAt
                })
                .ToList(),
            MigrationsPending = state.Migrations.Count > 0,
            Migrations = state.Migrations.ToList(),
            StagedSizeBytes = state.StagedSizeBytes,
            StagedFileCount = state.StagedFileCount,
            StagedPath = state.StagedPath,
            DeploymentMode = mode.ToString(),
            Instructions = mode == UpdateDeploymentMode.Manual ? BuildManualInstructions(state) : null,
            Error = state.Error,
            CheckedAt = state.CheckedAt,
            AppliedAt = state.AppliedAt,
            CanDownload = updateAvailable && !string.Equals(stage, nameof(UpdateStage.Applying), StringComparison.Ordinal),
            CanApply = stagedMatchesLatest && string.Equals(stage, nameof(UpdateStage.Ready), StringComparison.Ordinal)
        };
    }

    private SystemUpdateStatusResponse BuildDisabledStatus() => new()
    {
        Enabled = false,
        Repository = _options.Repository,
        Branch = ResolveBranch(),
        Stage = nameof(UpdateStage.Idle),
        DeploymentMode = ResolveMode().ToString()
    };

    private string BuildManualInstructions(UpdateState state)
    {
        var branch = string.IsNullOrWhiteSpace(state.Branch) ? ResolveBranch() : state.Branch;
        var builder = new StringBuilder();

        if (!string.IsNullOrWhiteSpace(_options.Deployment.WorkingDirectory))
            builder.AppendLine($"cd {_options.Deployment.WorkingDirectory}");

        builder.AppendLine($"git fetch origin {branch}");
        builder.AppendLine($"git merge --ff-only origin/{branch}");
        builder.AppendLine("docker compose -f backend/docker-compose.yml up -d --build");

        if (state.Migrations.Count > 0)
            builder.AppendLine("# Después del despliegue aplica las migraciones nuevas de backend/sql/migrations.");

        return builder.ToString().TrimEnd();
    }

    private async Task<(bool Success, string Error)> RunCommandAsync(string command, CancellationToken cancellationToken)
    {
        var workingDirectory = string.IsNullOrWhiteSpace(_options.Deployment.WorkingDirectory)
            ? AppContext.BaseDirectory
            : _options.Deployment.WorkingDirectory;

        if (!Directory.Exists(workingDirectory))
            return (false, $"La carpeta {workingDirectory} no existe en el servidor.");

        var startInfo = new ProcessStartInfo
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        if (OperatingSystem.IsWindows())
        {
            startInfo.FileName = "cmd.exe";
            startInfo.ArgumentList.Add("/c");
        }
        else
        {
            startInfo.FileName = "/bin/sh";
            startInfo.ArgumentList.Add("-c");
        }

        startInfo.ArgumentList.Add(command);

        using var process = new Process { StartInfo = startInfo };
        var output = new StringBuilder();

        process.OutputDataReceived += (_, args) =>
        {
            if (args.Data is null) return;
            lock (output) output.AppendLine(args.Data);
        };
        process.ErrorDataReceived += (_, args) =>
        {
            if (args.Data is null) return;
            lock (output) output.AppendLine(args.Data);
        };

        try
        {
            if (!process.Start())
                return (false, "No se pudo iniciar el comando de actualización.");
        }
        catch (Exception ex)
        {
            return (false, $"No se pudo iniciar el comando de actualización: {ex.Message}");
        }

        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        var timeout = TimeSpan.FromSeconds(Math.Max(30, _options.Deployment.TimeoutSeconds));
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(timeout);

        try
        {
            await process.WaitForExitAsync(timeoutCts.Token);
        }
        catch (OperationCanceledException)
        {
            try
            {
                process.Kill(entireProcessTree: true);
            }
            catch
            {
                // El proceso ya había terminado.
            }

            return (false, cancellationToken.IsCancellationRequested
                ? "La aplicación de la actualización se canceló."
                : $"El comando superó el límite de {timeout.TotalMinutes:0} minutos.");
        }

        // Espera a que terminen de llegar las últimas líneas de la salida redirigida.
        process.WaitForExit();

        if (process.ExitCode == 0) return (true, string.Empty);

        string details;
        lock (output) details = output.ToString().Trim();

        return (false, details.Length > 0
            ? $"El comando de actualización falló: {details}"
            : $"El comando de actualización terminó con código {process.ExitCode}.");
    }

    private static async Task<int> ExtractArchiveAsync(
        string archivePath,
        string destinationDirectory,
        CancellationToken cancellationToken)
    {
        var root = Path.GetFullPath(destinationDirectory);
        var rootPrefix = Path.EndsInDirectorySeparator(root) ? root : root + Path.DirectorySeparatorChar;

        await using var file = File.OpenRead(archivePath);
        await using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using var reader = new TarReader(gzip);

        var fileCount = 0;

        while (await reader.GetNextEntryAsync(cancellationToken: cancellationToken) is { } entry)
        {
            var name = entry.Name.Replace('\\', '/').TrimStart('.', '/');

            // El paquete de GitHub envuelve todo el repositorio en una carpeta raíz: se descarta.
            var separator = name.IndexOf('/');
            if (separator < 0) continue;

            var relative = name[(separator + 1)..];
            if (relative.Length == 0) continue;

            var target = Path.GetFullPath(Path.Combine(root, relative));
            if (!target.StartsWith(rootPrefix, StringComparison.Ordinal)) continue;

            if (entry.EntryType is TarEntryType.Directory)
            {
                Directory.CreateDirectory(target);
                continue;
            }

            // Los enlaces simbólicos se ignoran para no salir nunca de la carpeta de la versión.
            if (entry.EntryType is not (TarEntryType.RegularFile or TarEntryType.V7RegularFile)) continue;

            var directory = Path.GetDirectoryName(target);
            if (!string.IsNullOrWhiteSpace(directory)) Directory.CreateDirectory(directory);

            await using var output = File.Create(target);
            if (entry.DataStream is not null)
                await entry.DataStream.CopyToAsync(output, cancellationToken);

            fileCount++;
        }

        return fileCount;
    }

    private string? ResolveInstalled(UpdateState state)
    {
        if (!string.IsNullOrWhiteSpace(_options.CurrentVersion))
            return _options.CurrentVersion.Trim();

        var renderCommit = Environment.GetEnvironmentVariable(RenderCommitVariable);
        if (!string.IsNullOrWhiteSpace(renderCommit))
            return renderCommit.Trim();

        return string.IsNullOrWhiteSpace(state.InstalledCommit) ? null : state.InstalledCommit.Trim();
    }

    private string ResolveBranch()
    {
        if (!string.IsNullOrWhiteSpace(_options.Branch)) return _options.Branch.Trim();

        var renderBranch = Environment.GetEnvironmentVariable(RenderBranchVariable);
        if (!string.IsNullOrWhiteSpace(renderBranch)) return renderBranch.Trim();

        return "main";
    }

    private UpdateDeploymentMode ResolveMode() =>
        Enum.TryParse<UpdateDeploymentMode>(_options.Deployment.Mode, ignoreCase: true, out var mode)
            ? mode
            : UpdateDeploymentMode.Manual;

    private bool IsStale(UpdateState state)
    {
        if (state.CheckedAt is null) return true;
        var interval = TimeSpan.FromMinutes(Math.Max(5, _options.PollIntervalMinutes));
        return DateTimeOffset.UtcNow - state.CheckedAt.Value >= interval;
    }

    private UpdateState ReadState()
    {
        try
        {
            if (!File.Exists(StateFile)) return new UpdateState();
            var json = File.ReadAllText(StateFile);
            return JsonSerializer.Deserialize<UpdateState>(json, JsonOptions) ?? new UpdateState();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo leer el estado de actualizaciones.");
            return new UpdateState();
        }
    }

    private void WriteState(UpdateState state)
    {
        try
        {
            Directory.CreateDirectory(_root);
            File.WriteAllText(StateFile, JsonSerializer.Serialize(state, JsonOptions));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo guardar el estado de actualizaciones.");
        }
    }

    private static bool SameCommit(string? left, string? right)
    {
        if (string.IsNullOrWhiteSpace(left) || string.IsNullOrWhiteSpace(right)) return false;

        // Los commits pueden venir completos (40) o cortos: se comparan los primeros 12
        // caracteres, suficientes para distinguir versiones.
        var length = Math.Min(Math.Min(left.Length, right.Length), 12);
        return string.Compare(left, 0, right, 0, length, StringComparison.OrdinalIgnoreCase) == 0;
    }

    private static string ShortSha(string sha) => sha.Length > 7 ? sha[..7] : sha;

    private static string? ShortShaOrNull(string? sha) =>
        string.IsNullOrWhiteSpace(sha) ? null : ShortSha(sha);
}
