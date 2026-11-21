namespace Auth0rize.Infrastructure.Data.Queries;

public static class EmailConfigQueries
{
    public const string Get = """
        SELECT Id, Provider, Host, Port, UseSsl, Username, PasswordEncrypted, ApiKeyEncrypted, FromAddress, FromName, DateUpdate
        FROM security.EmailConfiguration
        WHERE Id = 1
        """;

    public const string Upsert = """
        INSERT INTO security.EmailConfiguration (Id, Provider, Host, Port, UseSsl, Username, PasswordEncrypted, ApiKeyEncrypted, FromAddress, FromName, DateUpdate)
        VALUES (1, @Provider, @Host, @Port, @UseSsl, @Username, @PasswordEncrypted, @ApiKeyEncrypted, @FromAddress, @FromName, NOW())
        ON CONFLICT (Id) DO UPDATE SET
            Provider = EXCLUDED.Provider,
            Host = EXCLUDED.Host,
            Port = EXCLUDED.Port,
            UseSsl = EXCLUDED.UseSsl,
            Username = EXCLUDED.Username,
            PasswordEncrypted = EXCLUDED.PasswordEncrypted,
            ApiKeyEncrypted = EXCLUDED.ApiKeyEncrypted,
            FromAddress = EXCLUDED.FromAddress,
            FromName = EXCLUDED.FromName,
            DateUpdate = NOW()
        """;

    public const string Delete = "DELETE FROM security.EmailConfiguration WHERE Id = 1";
}
