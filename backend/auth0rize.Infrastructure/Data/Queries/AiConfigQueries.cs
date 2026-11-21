namespace Auth0rize.Infrastructure.Data.Queries;

public static class AiConfigQueries
{
    public const string Get = """
        SELECT Id, Provider, BaseUrl, ApiKeyEncrypted, Model, IsEnabled, DateUpdate
        FROM security.AiConfiguration
        WHERE Id = 1
        """;

    public const string Upsert = """
        INSERT INTO security.AiConfiguration (Id, Provider, BaseUrl, ApiKeyEncrypted, Model, IsEnabled, DateUpdate)
        VALUES (1, @Provider, @BaseUrl, @ApiKeyEncrypted, @Model, @IsEnabled, NOW())
        ON CONFLICT (Id) DO UPDATE SET
            Provider = EXCLUDED.Provider,
            BaseUrl = EXCLUDED.BaseUrl,
            ApiKeyEncrypted = EXCLUDED.ApiKeyEncrypted,
            Model = EXCLUDED.Model,
            IsEnabled = EXCLUDED.IsEnabled,
            DateUpdate = NOW()
        """;

    public const string Delete = "DELETE FROM security.AiConfiguration WHERE Id = 1";
}
