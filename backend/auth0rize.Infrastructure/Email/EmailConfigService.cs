using Auth0rize.Domain.Exceptions;
using Auth0rize.Infrastructure.Data;
using Auth0rize.Infrastructure.Data.Queries;
using Auth0rize.Infrastructure.Security;
using Dapper;
using Microsoft.Extensions.Configuration;

namespace Auth0rize.Infrastructure.Email;

public sealed class EmailConfigService : IEmailConfigService
{
    private static readonly string[] ValidProviders = ["smtp", "brevo"];

    private const string BrevoApiHost = "api.brevo.com";

    private readonly IPostgresConnectionFactory _db;
    private readonly ICryptoService _cryptoService;
    private readonly IConfiguration _configuration;

    public EmailConfigService(IPostgresConnectionFactory db, ICryptoService cryptoService, IConfiguration configuration)
    {
        _db = db;
        _cryptoService = cryptoService;
        _configuration = configuration;
    }

    private sealed class EmailConfigRow
    {
        public long Id { get; init; }
        public string Provider { get; init; } = "smtp";
        public string Host { get; init; } = string.Empty;
        public int Port { get; init; }
        public bool UseSsl { get; init; }
        public string Username { get; init; } = string.Empty;
        public string PasswordEncrypted { get; init; } = string.Empty;
        public string ApiKeyEncrypted { get; init; } = string.Empty;
        public string FromAddress { get; init; } = string.Empty;
        public string FromName { get; init; } = string.Empty;
        public DateTime DateUpdate { get; init; }
    }

    public EmailConfigResponse Get()
    {
        var row = GetRow();
        if (row is not null)
        {
            var password = SafeDecrypt(row.PasswordEncrypted);
            var apiKey = SafeDecrypt(row.ApiKeyEncrypted);
            return new EmailConfigResponse
            {
                Provider = row.Provider,
                Host = row.Host,
                Port = row.Port,
                UseSsl = row.UseSsl,
                Username = row.Username,
                FromAddress = row.FromAddress,
                FromName = row.FromName,
                PasswordSet = !string.IsNullOrEmpty(password),
                ApiKeySet = !string.IsNullOrEmpty(apiKey),
                Configured = IsComplete(row.Provider, row.Host, row.Username, password, apiKey, row.FromAddress),
                Source = "db"
            };
        }

        var host = _configuration["Email:Host"] ?? string.Empty;
        var username = _configuration["Email:Username"] ?? string.Empty;
        var fromAddress = _configuration["Email:FromAddress"] ?? string.Empty;
        var fromName = _configuration["Email:FromName"] ?? "Auth0rize";
        var port = int.TryParse(_configuration["Email:Port"], out var parsedPort) ? parsedPort : 587;
        var settings = SettingsFromConfiguration();

        return new EmailConfigResponse
        {
            Provider = "smtp",
            Host = host,
            Port = port,
            UseSsl = true,
            Username = username,
            FromAddress = fromAddress,
            FromName = fromName,
            PasswordSet = settings is not null,
            ApiKeySet = false,
            Configured = settings is not null,
            Source = settings is not null ? "settings" : "none"
        };
    }

    public bool IsConfigured() => GetEffectiveSettings() is not null;

    public EmailSettings? GetEffectiveSettings()
    {
        var row = GetRow();
        if (row is not null)
        {
            var password = SafeDecrypt(row.PasswordEncrypted);
            var apiKey = SafeDecrypt(row.ApiKeyEncrypted);
            return IsComplete(row.Provider, row.Host, row.Username, password, apiKey, row.FromAddress)
                ? new EmailSettings(row.Provider, row.Host, row.Port, row.UseSsl, row.Username, password, row.FromAddress, row.FromName, apiKey)
                : null;
        }

        return SettingsFromConfiguration();
    }

    public async Task SaveAsync(EmailConfigRequest request, CancellationToken cancellationToken = default)
    {
        if (!ValidProviders.Contains(request.Provider))
            throw new ValidationException("Provider", "El proveedor debe ser smtp o brevo.");
        if (string.IsNullOrWhiteSpace(request.FromAddress))
            throw new ValidationException("FromAddress", "El correo remitente es obligatorio.");

        var isBrevo = string.Equals(request.Provider, "brevo", StringComparison.OrdinalIgnoreCase);
        var existing = GetRow();

        string? password = null;
        string? apiKey = null;
        string host;
        int port;
        bool useSsl;
        string username;

        if (isBrevo)
        {
            apiKey = request.ApiKey;
            if (string.IsNullOrWhiteSpace(apiKey) && existing is not null && string.Equals(existing.Provider, "brevo", StringComparison.OrdinalIgnoreCase))
                apiKey = SafeDecrypt(existing.ApiKeyEncrypted);
            if (string.IsNullOrWhiteSpace(apiKey))
                throw new ValidationException("ApiKey", "La clave de API de Brevo es obligatoria.");

            host = BrevoApiHost;
            port = 443;
            useSsl = true;
            username = string.Empty;
        }
        else
        {
            if (string.IsNullOrWhiteSpace(request.Host))
                throw new ValidationException("Host", "El host SMTP es obligatorio.");
            if (string.IsNullOrWhiteSpace(request.Username))
                throw new ValidationException("Username", "El usuario SMTP es obligatorio.");
            if (request.Port is < 1 or > 65535)
                throw new ValidationException("Port", "El puerto debe estar entre 1 y 65535.");

            password = request.Password;
            if (string.IsNullOrWhiteSpace(password))
                password = existing is null ? null : SafeDecrypt(existing.PasswordEncrypted);
            if (string.IsNullOrWhiteSpace(password))
                throw new ValidationException("Password", "La contraseña SMTP es obligatoria.");

            host = request.Host;
            port = request.Port;
            useSsl = request.UseSsl;
            username = request.Username;
        }

        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(EmailConfigQueries.Upsert, new
        {
            request.Provider,
            Host = host,
            Port = port,
            UseSsl = useSsl,
            Username = username,
            PasswordEncrypted = string.IsNullOrWhiteSpace(password) ? string.Empty : _cryptoService.Encrypt(password),
            ApiKeyEncrypted = string.IsNullOrWhiteSpace(apiKey) ? string.Empty : _cryptoService.Encrypt(apiKey),
            request.FromAddress,
            request.FromName
        });
    }

    public async Task DeleteAsync(CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(EmailConfigQueries.Delete);
    }

    private EmailConfigRow? GetRow()
    {
        using var connection = _db.CreateConnection();
        return connection.QuerySingleOrDefault<EmailConfigRow>(EmailConfigQueries.Get);
    }

    private EmailSettings? SettingsFromConfiguration()
    {
        var host = _configuration["Email:Host"];
        var username = _configuration["Email:Username"];
        var password = _configuration["Email:Password"];
        var fromAddress = _configuration["Email:FromAddress"];

        if (string.IsNullOrWhiteSpace(host) ||
            string.IsNullOrWhiteSpace(username) ||
            string.IsNullOrWhiteSpace(password) ||
            string.IsNullOrWhiteSpace(fromAddress))
            return null;

        return new EmailSettings(
            "smtp",
            host,
            int.TryParse(_configuration["Email:Port"], out var port) ? port : 587,
            true,
            username,
            password,
            fromAddress,
            _configuration["Email:FromName"] ?? "Auth0rize");
    }

    private static bool IsComplete(string provider, string host, string username, string password, string apiKey, string fromAddress)
    {
        if (string.Equals(provider, "brevo", StringComparison.OrdinalIgnoreCase))
            return !string.IsNullOrWhiteSpace(apiKey) && !string.IsNullOrWhiteSpace(fromAddress);

        return !string.IsNullOrWhiteSpace(host) &&
               !string.IsNullOrWhiteSpace(username) &&
               !string.IsNullOrWhiteSpace(password) &&
               !string.IsNullOrWhiteSpace(fromAddress);
    }

    private string SafeDecrypt(string cipherText)
    {
        if (string.IsNullOrWhiteSpace(cipherText)) return string.Empty;
        try { return _cryptoService.Decrypt(cipherText); }
        catch { return string.Empty; }
    }
}
