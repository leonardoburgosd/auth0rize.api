using Npgsql;

namespace Auth0rize.Infrastructure.Data;

public interface IPostgresConnectionFactory
{
    NpgsqlConnection CreateConnection();
}
