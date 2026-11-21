using Auth0rize.Domain.Exceptions;
using Auth0rize.Infrastructure.Data;
using Auth0rize.Infrastructure.Data.Queries;
using Auth0rize.Infrastructure.Security;
using Dapper;

namespace Auth0rize.Infrastructure.Storage;

public sealed class StorageConfigService : IStorageConfigService
{
    private static readonly string[] ValidProviders = ["local", "s3", "azure", "nextcloud"];

    private readonly IPostgresConnectionFactory _db;
    private readonly ICryptoService _cryptoService;

    public StorageConfigService(IPostgresConnectionFactory db, ICryptoService cryptoService)
    {
        _db = db;
        _cryptoService = cryptoService;
    }

    private sealed class StorageConfigRow
    {
        public long Id { get; init; }
        public string Provider { get; init; } = "local";
        public string LocalPath { get; init; } = string.Empty;
        public string S3Bucket { get; init; } = string.Empty;
        public string S3Region { get; init; } = string.Empty;
        public string S3AccessKey { get; init; } = string.Empty;
        public string S3SecretEncrypted { get; init; } = string.Empty;
        public string S3Endpoint { get; init; } = string.Empty;
        public bool S3UsePathStyle { get; init; }
        public string AzureAccount { get; init; } = string.Empty;
        public string AzureContainer { get; init; } = string.Empty;
        public string AzureKeyEncrypted { get; init; } = string.Empty;
        public string AzureEndpoint { get; init; } = string.Empty;
        public string NextcloudBaseUrl { get; init; } = string.Empty;
        public string NextcloudUsername { get; init; } = string.Empty;
        public string NextcloudPasswordEncrypted { get; init; } = string.Empty;
        public string NextcloudFolder { get; init; } = string.Empty;
        public bool IsEnabled { get; init; }
        public DateTime DateUpdate { get; init; }
    }

    public StorageConfigResponse Get()
    {
        var row = GetRow();
        if (row is null)
        {
            return new StorageConfigResponse
            {
                Provider = "local",
                IsEnabled = false,
                Configured = false,
                Source = "none"
            };
        }

        var s3Secret = SafeDecrypt(row.S3SecretEncrypted);
        var azureKey = SafeDecrypt(row.AzureKeyEncrypted);
        var nextcloudPassword = SafeDecrypt(row.NextcloudPasswordEncrypted);

        return new StorageConfigResponse
        {
            Provider = row.Provider,
            LocalPath = row.LocalPath,
            S3Bucket = row.S3Bucket,
            S3Region = row.S3Region,
            S3AccessKey = row.S3AccessKey,
            S3Endpoint = row.S3Endpoint,
            S3UsePathStyle = row.S3UsePathStyle,
            S3SecretSet = !string.IsNullOrEmpty(s3Secret),
            AzureAccount = row.AzureAccount,
            AzureContainer = row.AzureContainer,
            AzureEndpoint = row.AzureEndpoint,
            AzureKeySet = !string.IsNullOrEmpty(azureKey),
            NextcloudBaseUrl = row.NextcloudBaseUrl,
            NextcloudUsername = row.NextcloudUsername,
            NextcloudFolder = row.NextcloudFolder,
            NextcloudPasswordSet = !string.IsNullOrEmpty(nextcloudPassword),
            IsEnabled = row.IsEnabled,
            Configured = IsComplete(row.Provider, row.LocalPath, row.S3Bucket, row.S3Region,
                row.S3AccessKey, s3Secret, row.AzureAccount, row.AzureContainer, azureKey,
                row.NextcloudBaseUrl, row.NextcloudUsername, nextcloudPassword),
            Source = "db"
        };
    }

    public bool IsConfigured() => GetEffectiveSettings() is not null;

    public StorageSettings? GetEffectiveSettings()
    {
        var row = GetRow();
        if (row is null) return null;

        var s3Secret = SafeDecrypt(row.S3SecretEncrypted);
        var azureKey = SafeDecrypt(row.AzureKeyEncrypted);
        var nextcloudPassword = SafeDecrypt(row.NextcloudPasswordEncrypted);

        return IsComplete(row.Provider, row.LocalPath, row.S3Bucket, row.S3Region,
            row.S3AccessKey, s3Secret, row.AzureAccount, row.AzureContainer, azureKey,
            row.NextcloudBaseUrl, row.NextcloudUsername, nextcloudPassword) && row.IsEnabled
            ? new StorageSettings(
                row.Provider,
                row.LocalPath,
                row.S3Bucket,
                row.S3Region,
                row.S3AccessKey,
                s3Secret,
                row.S3Endpoint,
                row.S3UsePathStyle,
                row.AzureAccount,
                row.AzureContainer,
                azureKey,
                row.AzureEndpoint,
                row.NextcloudBaseUrl,
                row.NextcloudUsername,
                nextcloudPassword,
                row.NextcloudFolder,
                row.IsEnabled)
            : null;
    }

    public async Task SaveAsync(StorageConfigRequest request, CancellationToken cancellationToken = default)
    {
        var provider = (request.Provider ?? string.Empty).Trim().ToLowerInvariant();
        if (!ValidProviders.Contains(provider))
            throw new ValidationException("Provider", "El proveedor debe ser local, s3, azure o nextcloud.");

        var existing = GetRow();
        var sameProvider = existing is not null &&
            string.Equals(existing.Provider, provider, StringComparison.OrdinalIgnoreCase);

        var localPath = request.LocalPath?.Trim() ?? string.Empty;
        var s3Bucket = request.S3Bucket?.Trim() ?? string.Empty;
        var s3Region = request.S3Region?.Trim() ?? string.Empty;
        var s3AccessKey = request.S3AccessKey?.Trim() ?? string.Empty;
        var s3Endpoint = request.S3Endpoint?.Trim() ?? string.Empty;
        var azureAccount = request.AzureAccount?.Trim() ?? string.Empty;
        var azureContainer = request.AzureContainer?.Trim() ?? string.Empty;
        var azureEndpoint = request.AzureEndpoint?.Trim() ?? string.Empty;
        var nextcloudBaseUrl = (request.NextcloudBaseUrl?.Trim() ?? string.Empty).TrimEnd('/');
        var nextcloudUsername = request.NextcloudUsername?.Trim() ?? string.Empty;
        var nextcloudFolder = (request.NextcloudFolder?.Trim() ?? string.Empty).Trim('/');

        string? s3Secret = request.S3SecretKey;
        string? azureKey = request.AzureKey;
        string? nextcloudPassword = request.NextcloudPassword;

        switch (provider)
        {
            case "local":
                if (string.IsNullOrWhiteSpace(localPath))
                    throw new ValidationException("LocalPath", "La ruta de la carpeta local es obligatoria.");
                s3Bucket = s3Region = s3AccessKey = s3Endpoint = string.Empty;
                azureAccount = azureContainer = azureEndpoint = string.Empty;
                nextcloudBaseUrl = nextcloudUsername = nextcloudFolder = string.Empty;
                s3Secret = azureKey = nextcloudPassword = null;
                break;

            case "s3":
                if (string.IsNullOrWhiteSpace(s3Bucket))
                    throw new ValidationException("S3Bucket", "El bucket de S3 es obligatorio.");
                if (string.IsNullOrWhiteSpace(s3Region))
                    throw new ValidationException("S3Region", "La región de S3 es obligatoria.");
                if (string.IsNullOrWhiteSpace(s3AccessKey))
                    throw new ValidationException("S3AccessKey", "La access key de S3 es obligatoria.");
                if (string.IsNullOrWhiteSpace(s3Secret) && sameProvider)
                    s3Secret = SafeDecrypt(existing!.S3SecretEncrypted);
                if (string.IsNullOrWhiteSpace(s3Secret))
                    throw new ValidationException("S3SecretKey", "La secret key de S3 es obligatoria.");
                localPath = string.Empty;
                azureAccount = azureContainer = azureEndpoint = string.Empty;
                nextcloudBaseUrl = nextcloudUsername = nextcloudFolder = string.Empty;
                azureKey = nextcloudPassword = null;
                break;

            case "azure":
                if (string.IsNullOrWhiteSpace(azureAccount))
                    throw new ValidationException("AzureAccount", "La cuenta de Azure es obligatoria.");
                if (string.IsNullOrWhiteSpace(azureContainer))
                    throw new ValidationException("AzureContainer", "El contenedor de Azure es obligatorio.");
                if (string.IsNullOrWhiteSpace(azureKey) && sameProvider)
                    azureKey = SafeDecrypt(existing!.AzureKeyEncrypted);
                if (string.IsNullOrWhiteSpace(azureKey))
                    throw new ValidationException("AzureKey", "La clave de acceso de Azure es obligatoria.");
                localPath = string.Empty;
                s3Bucket = s3Region = s3AccessKey = s3Endpoint = string.Empty;
                nextcloudBaseUrl = nextcloudUsername = nextcloudFolder = string.Empty;
                s3Secret = nextcloudPassword = null;
                break;

            case "nextcloud":
                if (string.IsNullOrWhiteSpace(nextcloudBaseUrl))
                    throw new ValidationException("NextcloudBaseUrl", "La URL base de Nextcloud es obligatoria.");
                if (!Uri.TryCreate(nextcloudBaseUrl, UriKind.Absolute, out var nextcloudUri) ||
                    (nextcloudUri.Scheme != Uri.UriSchemeHttp && nextcloudUri.Scheme != Uri.UriSchemeHttps))
                    throw new ValidationException("NextcloudBaseUrl", "La URL base de Nextcloud no es válida.");
                if (string.IsNullOrWhiteSpace(nextcloudUsername))
                    throw new ValidationException("NextcloudUsername", "El usuario de Nextcloud es obligatorio.");
                if (string.IsNullOrWhiteSpace(nextcloudPassword) && sameProvider)
                    nextcloudPassword = SafeDecrypt(existing!.NextcloudPasswordEncrypted);
                if (string.IsNullOrWhiteSpace(nextcloudPassword))
                    throw new ValidationException("NextcloudPassword", "La contraseña o app password de Nextcloud es obligatoria.");
                if (string.IsNullOrWhiteSpace(nextcloudFolder))
                    nextcloudFolder = "Auth0rize";
                localPath = string.Empty;
                s3Bucket = s3Region = s3AccessKey = s3Endpoint = string.Empty;
                azureAccount = azureContainer = azureEndpoint = string.Empty;
                s3Secret = azureKey = null;
                break;
        }

        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(StorageConfigQueries.Upsert, new
        {
            Provider = provider,
            LocalPath = localPath,
            S3Bucket = s3Bucket,
            S3Region = s3Region,
            S3AccessKey = s3AccessKey,
            S3SecretEncrypted = EncryptOrEmpty(s3Secret),
            S3Endpoint = s3Endpoint,
            S3UsePathStyle = provider == "s3" && request.S3UsePathStyle,
            AzureAccount = azureAccount,
            AzureContainer = azureContainer,
            AzureKeyEncrypted = EncryptOrEmpty(azureKey),
            AzureEndpoint = azureEndpoint,
            NextcloudBaseUrl = nextcloudBaseUrl,
            NextcloudUsername = nextcloudUsername,
            NextcloudPasswordEncrypted = EncryptOrEmpty(nextcloudPassword),
            NextcloudFolder = nextcloudFolder,
            request.IsEnabled
        });
    }

    public async Task DeleteAsync(CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(StorageConfigQueries.Delete);
    }

    private StorageConfigRow? GetRow()
    {
        using var connection = _db.CreateConnection();
        return connection.QuerySingleOrDefault<StorageConfigRow>(StorageConfigQueries.Get);
    }

    private string EncryptOrEmpty(string? value) =>
        string.IsNullOrWhiteSpace(value) ? string.Empty : _cryptoService.Encrypt(value);

    private static bool IsComplete(
        string provider,
        string localPath,
        string s3Bucket,
        string s3Region,
        string s3AccessKey,
        string s3Secret,
        string azureAccount,
        string azureContainer,
        string azureKey,
        string nextcloudBaseUrl,
        string nextcloudUsername,
        string nextcloudPassword) =>
        provider.ToLowerInvariant() switch
        {
            "local" => !string.IsNullOrWhiteSpace(localPath),
            "s3" => !string.IsNullOrWhiteSpace(s3Bucket) &&
                    !string.IsNullOrWhiteSpace(s3Region) &&
                    !string.IsNullOrWhiteSpace(s3AccessKey) &&
                    !string.IsNullOrWhiteSpace(s3Secret),
            "azure" => !string.IsNullOrWhiteSpace(azureAccount) &&
                       !string.IsNullOrWhiteSpace(azureContainer) &&
                       !string.IsNullOrWhiteSpace(azureKey),
            "nextcloud" => !string.IsNullOrWhiteSpace(nextcloudBaseUrl) &&
                           !string.IsNullOrWhiteSpace(nextcloudUsername) &&
                           !string.IsNullOrWhiteSpace(nextcloudPassword),
            _ => false
        };

    private string SafeDecrypt(string cipherText)
    {
        if (string.IsNullOrWhiteSpace(cipherText)) return string.Empty;
        try { return _cryptoService.Decrypt(cipherText); }
        catch { return string.Empty; }
    }
}
