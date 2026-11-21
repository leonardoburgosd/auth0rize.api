namespace Auth0rize.Infrastructure.Data.Queries;

public static class StorageConfigQueries
{
    public const string Get = """
        SELECT Id, Provider, LocalPath,
               S3Bucket, S3Region, S3AccessKey, S3SecretEncrypted, S3Endpoint, S3UsePathStyle,
               AzureAccount, AzureContainer, AzureKeyEncrypted, AzureEndpoint,
               NextcloudBaseUrl, NextcloudUsername, NextcloudPasswordEncrypted, NextcloudFolder,
               IsEnabled, DateUpdate
        FROM security.StorageConfiguration
        WHERE Id = 1
        """;

    public const string Upsert = """
        INSERT INTO security.StorageConfiguration
            (Id, Provider, LocalPath,
             S3Bucket, S3Region, S3AccessKey, S3SecretEncrypted, S3Endpoint, S3UsePathStyle,
             AzureAccount, AzureContainer, AzureKeyEncrypted, AzureEndpoint,
             NextcloudBaseUrl, NextcloudUsername, NextcloudPasswordEncrypted, NextcloudFolder,
             IsEnabled, DateUpdate)
        VALUES
            (1, @Provider, @LocalPath,
             @S3Bucket, @S3Region, @S3AccessKey, @S3SecretEncrypted, @S3Endpoint, @S3UsePathStyle,
             @AzureAccount, @AzureContainer, @AzureKeyEncrypted, @AzureEndpoint,
             @NextcloudBaseUrl, @NextcloudUsername, @NextcloudPasswordEncrypted, @NextcloudFolder,
             @IsEnabled, NOW())
        ON CONFLICT (Id) DO UPDATE SET
            Provider = EXCLUDED.Provider,
            LocalPath = EXCLUDED.LocalPath,
            S3Bucket = EXCLUDED.S3Bucket,
            S3Region = EXCLUDED.S3Region,
            S3AccessKey = EXCLUDED.S3AccessKey,
            S3SecretEncrypted = EXCLUDED.S3SecretEncrypted,
            S3Endpoint = EXCLUDED.S3Endpoint,
            S3UsePathStyle = EXCLUDED.S3UsePathStyle,
            AzureAccount = EXCLUDED.AzureAccount,
            AzureContainer = EXCLUDED.AzureContainer,
            AzureKeyEncrypted = EXCLUDED.AzureKeyEncrypted,
            AzureEndpoint = EXCLUDED.AzureEndpoint,
            NextcloudBaseUrl = EXCLUDED.NextcloudBaseUrl,
            NextcloudUsername = EXCLUDED.NextcloudUsername,
            NextcloudPasswordEncrypted = EXCLUDED.NextcloudPasswordEncrypted,
            NextcloudFolder = EXCLUDED.NextcloudFolder,
            IsEnabled = EXCLUDED.IsEnabled,
            DateUpdate = NOW()
        """;

    public const string Delete = "DELETE FROM security.StorageConfiguration WHERE Id = 1";
}
