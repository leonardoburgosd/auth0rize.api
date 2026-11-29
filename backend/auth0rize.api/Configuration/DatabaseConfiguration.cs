using Npgsql;

namespace Auth0rize.Api.Configuration;

public static class DatabaseConfiguration
{
    /// <summary>
    /// Render (and other PaaS providers) expose the PostgreSQL connection as a
    /// <c>postgres://user:password@host:port/database</c> URL. Npgsql expects the
    /// keyword/value format, so translate it before the configuration is read by
    /// the repositories and health checks.
    /// </summary>
    public static void ApplyDatabaseUrl(IConfiguration configuration)
    {
        var databaseUrl = Environment.GetEnvironmentVariable("DATABASE_URL");
        if (string.IsNullOrWhiteSpace(databaseUrl))
        {
            return;
        }

        if (!Uri.TryCreate(databaseUrl, UriKind.Absolute, out var uri) ||
            (!string.Equals(uri.Scheme, "postgres", StringComparison.OrdinalIgnoreCase) &&
             !string.Equals(uri.Scheme, "postgresql", StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException("DATABASE_URL must be a valid postgres:// or postgresql:// URL.");
        }

        var userInfo = uri.UserInfo.Split(':', 2);

        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.IsDefaultPort ? 5432 : uri.Port,
            Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')),
            Username = Uri.UnescapeDataString(userInfo[0]),
            Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : null,
            SslMode = SslMode.Prefer
        };

        configuration["ConnectionStrings:Default"] = builder.ConnectionString;
    }
}
