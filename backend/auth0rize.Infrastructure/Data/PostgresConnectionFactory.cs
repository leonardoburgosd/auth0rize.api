using Microsoft.Extensions.Configuration;
using Npgsql;

namespace Auth0rize.Infrastructure.Data;

public sealed class PostgresConnectionFactory(IConfiguration configuration) : IPostgresConnectionFactory, IDisposable
{
    private readonly string _connectionString = configuration["ConnectionStrings:Default"]
        ?? throw new InvalidOperationException("Connection string 'Default' not found in configuration.");

    public NpgsqlConnection CreateConnection()
    {
        var connection = new NpgsqlConnection(_connectionString);
        connection.Open();
        return connection;
    }

    public void Dispose()
    {
    }
}
