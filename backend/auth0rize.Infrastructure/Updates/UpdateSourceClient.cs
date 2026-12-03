using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Auth0rize.Infrastructure.Updates;

public sealed record GitHubCommit(
    string Sha,
    string Message,
    string AuthorName,
    DateTimeOffset? CommittedAt);

public sealed record GitHubFileChange(
    string FileName,
    string? Status,
    int Additions,
    int Deletions);

public sealed record GitHubComparison(
    int AheadBy,
    int TotalCommits,
    IReadOnlyList<GitHubCommit> Commits,
    IReadOnlyList<GitHubFileChange> Files);

/// <summary>Origen de las versiones publicadas (GitHub) y disparador del despliegue.</summary>
public interface IUpdateSourceClient
{
    Task<GitHubCommit?> GetLatestCommitAsync(string repository, string branch, CancellationToken cancellationToken);

    Task<GitHubComparison?> CompareAsync(string repository, string baseSha, string headSha, CancellationToken cancellationToken);

    Task<(bool Success, string? Error)> DownloadArchiveAsync(
        string repository,
        string sha,
        string destinationPath,
        CancellationToken cancellationToken);

    Task<(bool Success, string? Error)> TriggerDeployHookAsync(string hookUrl, CancellationToken cancellationToken);
}

public sealed class UpdateSourceClient : IUpdateSourceClient
{
    private const int MaxArchiveBytes = 256 * 1024 * 1024;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly UpdateOptions _options;
    private readonly ILogger<UpdateSourceClient> _logger;

    public UpdateSourceClient(
        IHttpClientFactory httpClientFactory,
        IOptions<UpdateOptions> options,
        ILogger<UpdateSourceClient> logger)
    {
        _httpClientFactory = httpClientFactory;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<GitHubCommit?> GetLatestCommitAsync(
        string repository,
        string branch,
        CancellationToken cancellationToken)
    {
        using var client = CreateGitHubClient();
        var url = $"https://api.github.com/repos/{repository}/commits?sha={Uri.EscapeDataString(branch)}&per_page=1";

        using var response = await client.GetAsync(url, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            LogFailure(response, "consultar los commits");
            return null;
        }

        var commits = await response.Content.ReadFromJsonAsync<List<GitHubCommitDto>>(JsonOptions, cancellationToken);
        var latest = commits?.FirstOrDefault();
        if (latest is null || string.IsNullOrWhiteSpace(latest.Sha)) return null;

        return new GitHubCommit(
            latest.Sha,
            FirstLine(latest.Commit?.Message),
            latest.Commit?.Author?.Name ?? latest.Author?.Login ?? string.Empty,
            latest.Commit?.Author?.Date);
    }

    public async Task<GitHubComparison?> CompareAsync(
        string repository,
        string baseSha,
        string headSha,
        CancellationToken cancellationToken)
    {
        using var client = CreateGitHubClient();
        var url = $"https://api.github.com/repos/{repository}/compare/{baseSha}...{headSha}";

        using var response = await client.GetAsync(url, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            // El commit instalado puede no estar en el historial de la rama (por ejemplo una
            // instalación hecha desde otra rama): no hay comparación posible.
            LogFailure(response, "comparar las versiones");
            return null;
        }

        var comparison = await response.Content.ReadFromJsonAsync<GitHubComparisonDto>(JsonOptions, cancellationToken);
        if (comparison is null) return null;

        var commits = (comparison.Commits ?? new List<GitHubCommitDto>())
            .OrderByDescending(commit => commit.Commit?.Author?.Date ?? DateTimeOffset.MinValue)
            .Select(commit => new GitHubCommit(
                commit.Sha ?? string.Empty,
                FirstLine(commit.Commit?.Message),
                commit.Commit?.Author?.Name ?? commit.Author?.Login ?? string.Empty,
                commit.Commit?.Author?.Date))
            .Where(commit => !string.IsNullOrWhiteSpace(commit.Sha))
            .ToList();

        var files = (comparison.Files ?? new List<GitHubFileDto>())
            .Select(file => new GitHubFileChange(
                file.Filename ?? string.Empty,
                file.Status,
                file.Additions,
                file.Deletions))
            .Where(file => !string.IsNullOrWhiteSpace(file.FileName))
            .ToList();

        return new GitHubComparison(comparison.AheadBy, comparison.TotalCommits, commits, files);
    }

    public async Task<(bool Success, string? Error)> DownloadArchiveAsync(
        string repository,
        string sha,
        string destinationPath,
        CancellationToken cancellationToken)
    {
        using var client = _httpClientFactory.CreateClient();
        client.Timeout = TimeSpan.FromMinutes(10);
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Auth0rize-Updater");
        AddAuthorization(client);

        using var response = await client.GetAsync(
            $"https://codeload.github.com/{repository}/tar.gz/{sha}",
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            return (false, $"GitHub respondió {(int)response.StatusCode} al descargar la versión {ShortSha(sha)}.");
        }

        var directory = Path.GetDirectoryName(destinationPath);
        if (!string.IsNullOrWhiteSpace(directory)) Directory.CreateDirectory(directory);

        await using var source = await response.Content.ReadAsStreamAsync(cancellationToken);
        await using var target = File.Create(destinationPath);

        // Verifica la firma gzip antes de guardar para no dejar archivos inválidos.
        var buffer = new byte[81920];
        var total = 0L;
        var firstChunk = true;

        int read;
        while ((read = await source.ReadAsync(buffer.AsMemory(), cancellationToken)) > 0)
        {
            if (firstChunk)
            {
                firstChunk = false;
                if (read < 2 || buffer[0] != 0x1F || buffer[1] != 0x8B)
                    return (false, "La descarga de GitHub no es un paquete tar.gz válido.");
            }

            total += read;
            if (total > MaxArchiveBytes)
                return (false, "El paquete de la actualización supera el tamaño máximo permitido.");

            await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
        }

        if (total == 0) return (false, "GitHub devolvió un paquete vacío.");

        return (true, null);
    }

    public async Task<(bool Success, string? Error)> TriggerDeployHookAsync(
        string hookUrl,
        CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(hookUrl, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
        {
            return (false, "El Deploy Hook configurado no es una URL válida.");
        }

        using var client = _httpClientFactory.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(60);
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Auth0rize-Updater");

        using var content = new StringContent(string.Empty);
        using var response = await client.PostAsync(uri, content, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            return (false, $"El servicio de despliegue respondió {(int)response.StatusCode}.");
        }

        return (true, null);
    }

    private HttpClient CreateGitHubClient()
    {
        var client = _httpClientFactory.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(30);
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Auth0rize-Updater");
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        client.DefaultRequestHeaders.TryAddWithoutValidation("X-GitHub-Api-Version", "2022-11-28");
        AddAuthorization(client);
        return client;
    }

    private void AddAuthorization(HttpClient client)
    {
        if (!string.IsNullOrWhiteSpace(_options.GitHubToken))
        {
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", _options.GitHubToken.Trim());
        }
    }

    private void LogFailure(HttpResponseMessage response, string action)
    {
        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.NotFound)
        {
            _logger.LogWarning(
                "GitHub no permite {Action} del repositorio {Repository}. Revisa Updates__Repository y Updates__GitHubToken.",
                action,
                _options.Repository);
            return;
        }

        if (response.StatusCode == HttpStatusCode.Forbidden &&
            response.Headers.TryGetValues("x-ratelimit-remaining", out var remaining) &&
            remaining.FirstOrDefault() == "0")
        {
            _logger.LogWarning("GitHub limitó las peticiones: configura Updates__GitHubToken para ampliar el límite.");
            return;
        }

        _logger.LogWarning("GitHub respondió {Status} al {Action}.", (int)response.StatusCode, action);
    }

    private static string FirstLine(string? message)
    {
        if (string.IsNullOrWhiteSpace(message)) return string.Empty;
        var newLine = message.IndexOfAny(new[] { '\r', '\n' });
        return newLine < 0 ? message.Trim() : message[..newLine].Trim();
    }

    private static string ShortSha(string sha) => sha.Length > 7 ? sha[..7] : sha;
}

internal sealed class GitHubCommitDto
{
    [JsonPropertyName("sha")] public string? Sha { get; set; }
    [JsonPropertyName("commit")] public GitHubCommitDetailDto? Commit { get; set; }
    [JsonPropertyName("author")] public GitHubUserDto? Author { get; set; }
}

internal sealed class GitHubCommitDetailDto
{
    [JsonPropertyName("message")] public string? Message { get; set; }
    [JsonPropertyName("author")] public GitHubSignatureDto? Author { get; set; }
}

internal sealed class GitHubSignatureDto
{
    [JsonPropertyName("name")] public string? Name { get; set; }
    [JsonPropertyName("date")] public DateTimeOffset? Date { get; set; }
}

internal sealed class GitHubUserDto
{
    [JsonPropertyName("login")] public string? Login { get; set; }
}

internal sealed class GitHubComparisonDto
{
    [JsonPropertyName("ahead_by")] public int AheadBy { get; set; }
    [JsonPropertyName("total_commits")] public int TotalCommits { get; set; }
    [JsonPropertyName("commits")] public List<GitHubCommitDto>? Commits { get; set; }
    [JsonPropertyName("files")] public List<GitHubFileDto>? Files { get; set; }
}

internal sealed class GitHubFileDto
{
    [JsonPropertyName("filename")] public string? Filename { get; set; }
    [JsonPropertyName("status")] public string? Status { get; set; }
    [JsonPropertyName("additions")] public int Additions { get; set; }
    [JsonPropertyName("deletions")] public int Deletions { get; set; }
}
