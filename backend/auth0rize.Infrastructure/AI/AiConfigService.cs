using Auth0rize.Domain.Exceptions;
using Auth0rize.Infrastructure.Data;
using Auth0rize.Infrastructure.Data.Queries;
using Auth0rize.Infrastructure.Security;
using Dapper;
using Microsoft.Extensions.Configuration;

namespace Auth0rize.Infrastructure.AI;

public sealed class AiConfigService : IAiConfigService
{
    private static readonly string[] ValidProviders = ["groq", "cerebras", "openrouter", "ollama"];

    private static readonly IReadOnlyDictionary<string, string> DefaultBaseUrls =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["groq"] = "https://api.groq.com/openai/v1",
            ["cerebras"] = "https://api.cerebras.ai/v1",
            ["openrouter"] = "https://openrouter.ai/api/v1",
            ["ollama"] = "https://ollama.com/v1"
        };

    private readonly IPostgresConnectionFactory _db;
    private readonly ICryptoService _cryptoService;
    private readonly IConfiguration _configuration;

    public AiConfigService(IPostgresConnectionFactory db, ICryptoService cryptoService, IConfiguration configuration)
    {
        _db = db;
        _cryptoService = cryptoService;
        _configuration = configuration;
    }

    private sealed class AiConfigRow
    {
        public long Id { get; init; }
        public string Provider { get; init; } = "groq";
        public string BaseUrl { get; init; } = string.Empty;
        public string ApiKeyEncrypted { get; init; } = string.Empty;
        public string Model { get; init; } = string.Empty;
        public bool IsEnabled { get; init; }
        public DateTime DateUpdate { get; init; }
    }

    public AiConfigResponse Get()
    {
        var row = GetRow();
        if (row is not null)
        {
            var apiKey = SafeDecrypt(row.ApiKeyEncrypted);
            return new AiConfigResponse
            {
                Provider = row.Provider,
                BaseUrl = row.BaseUrl,
                Model = row.Model,
                IsEnabled = row.IsEnabled,
                ApiKeySet = !string.IsNullOrEmpty(apiKey),
                Configured = IsComplete(row.BaseUrl, apiKey, row.Model),
                Source = "db"
            };
        }

        var settings = SettingsFromConfiguration();
        if (settings is not null)
        {
            return new AiConfigResponse
            {
                Provider = settings.Provider,
                BaseUrl = settings.BaseUrl,
                Model = settings.Model,
                IsEnabled = settings.IsEnabled,
                ApiKeySet = !string.IsNullOrEmpty(settings.ApiKey),
                Configured = true,
                Source = "settings"
            };
        }

        return new AiConfigResponse
        {
            Provider = "groq",
            BaseUrl = DefaultBaseUrls["groq"],
            Model = string.Empty,
            IsEnabled = false,
            ApiKeySet = false,
            Configured = false,
            Source = "none"
        };
    }

    public bool IsConfigured() => GetEffectiveSettings() is not null;

    /// <summary>Configuración tal y como está guardada, sin exigir que esté completa ni habilitada.</summary>
    public AiSettings? GetStoredSettings()
    {
        var row = GetRow();
        if (row is null) return null;
        return new AiSettings(row.Provider, row.BaseUrl, SafeDecrypt(row.ApiKeyEncrypted), row.Model, row.IsEnabled);
    }

    public AiSettings? GetEffectiveSettings()
    {
        var row = GetRow();
        if (row is not null)
        {
            var apiKey = SafeDecrypt(row.ApiKeyEncrypted);
            return IsComplete(row.BaseUrl, apiKey, row.Model) && row.IsEnabled
                ? new AiSettings(row.Provider, row.BaseUrl, apiKey, row.Model, row.IsEnabled)
                : null;
        }

        return SettingsFromConfiguration();
    }

    public async Task SaveAsync(AiConfigRequest request, CancellationToken cancellationToken = default)
    {
        if (!ValidProviders.Contains(request.Provider))
            throw new ValidationException("Provider", "El proveedor debe ser groq, cerebras, openrouter u ollama.");
        if (string.IsNullOrWhiteSpace(request.BaseUrl))
            throw new ValidationException("BaseUrl", "La URL base del API es obligatoria.");
        if (string.IsNullOrWhiteSpace(request.Model))
            throw new ValidationException("Model", "El modelo es obligatorio.");

        var existing = GetRow();
        var apiKey = request.ApiKey;
        if (string.IsNullOrWhiteSpace(apiKey))
            apiKey = existing is not null && string.Equals(existing.Provider, request.Provider, StringComparison.OrdinalIgnoreCase)
                ? SafeDecrypt(existing.ApiKeyEncrypted)
                : null;
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new ValidationException("ApiKey", "La clave del API es obligatoria.");

        var baseUrl = request.BaseUrl.Trim().TrimEnd('/');

        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(AiConfigQueries.Upsert, new
        {
            request.Provider,
            BaseUrl = baseUrl,
            ApiKeyEncrypted = _cryptoService.Encrypt(apiKey),
            request.Model,
            request.IsEnabled
        });
    }

    public async Task DeleteAsync(CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(AiConfigQueries.Delete);
    }

    private AiConfigRow? GetRow()
    {
        using var connection = _db.CreateConnection();
        return connection.QuerySingleOrDefault<AiConfigRow>(AiConfigQueries.Get);
    }

    private AiSettings? SettingsFromConfiguration()
    {
        var provider = _configuration["AI:Provider"];
        var baseUrl = _configuration["AI:BaseUrl"];
        var apiKey = _configuration["AI:ApiKey"];
        var model = _configuration["AI:Model"];
        var isEnabled = bool.TryParse(_configuration["AI:IsEnabled"], out var parsedEnabled) && parsedEnabled;

        if (string.IsNullOrWhiteSpace(provider) ||
            string.IsNullOrWhiteSpace(baseUrl) ||
            string.IsNullOrWhiteSpace(apiKey) ||
            string.IsNullOrWhiteSpace(model) ||
            !isEnabled)
            return null;

        return new AiSettings(provider, baseUrl.TrimEnd('/'), apiKey, model, isEnabled);
    }

    private static bool IsComplete(string baseUrl, string apiKey, string model) =>
        !string.IsNullOrWhiteSpace(baseUrl) &&
        !string.IsNullOrWhiteSpace(apiKey) &&
        !string.IsNullOrWhiteSpace(model);

    private string SafeDecrypt(string cipherText)
    {
        if (string.IsNullOrWhiteSpace(cipherText)) return string.Empty;
        try { return _cryptoService.Decrypt(cipherText); }
        catch { return string.Empty; }
    }
}
