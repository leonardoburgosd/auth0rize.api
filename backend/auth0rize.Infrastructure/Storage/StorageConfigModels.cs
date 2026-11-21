namespace Auth0rize.Infrastructure.Storage;

public sealed record StorageSettings(
    string Provider,
    string LocalPath,
    string S3Bucket,
    string S3Region,
    string S3AccessKey,
    string S3SecretKey,
    string S3Endpoint,
    bool S3UsePathStyle,
    string AzureAccount,
    string AzureContainer,
    string AzureKey,
    string AzureEndpoint,
    string NextcloudBaseUrl,
    string NextcloudUsername,
    string NextcloudPassword,
    string NextcloudFolder,
    bool IsEnabled);

public sealed class StorageConfigRequest
{
    public string Provider { get; init; } = "local";
    public string LocalPath { get; init; } = string.Empty;

    public string S3Bucket { get; init; } = string.Empty;
    public string S3Region { get; init; } = string.Empty;
    public string S3AccessKey { get; init; } = string.Empty;
    public string? S3SecretKey { get; init; }
    public string S3Endpoint { get; init; } = string.Empty;
    public bool S3UsePathStyle { get; init; }

    public string AzureAccount { get; init; } = string.Empty;
    public string AzureContainer { get; init; } = string.Empty;
    public string? AzureKey { get; init; }
    public string AzureEndpoint { get; init; } = string.Empty;

    public string NextcloudBaseUrl { get; init; } = string.Empty;
    public string NextcloudUsername { get; init; } = string.Empty;
    public string? NextcloudPassword { get; init; }
    public string NextcloudFolder { get; init; } = string.Empty;

    public bool IsEnabled { get; init; } = true;
}

public sealed class StorageConfigResponse
{
    public string Provider { get; init; } = "local";
    public string LocalPath { get; init; } = string.Empty;

    public string S3Bucket { get; init; } = string.Empty;
    public string S3Region { get; init; } = string.Empty;
    public string S3AccessKey { get; init; } = string.Empty;
    public string S3Endpoint { get; init; } = string.Empty;
    public bool S3UsePathStyle { get; init; }
    public bool S3SecretSet { get; init; }

    public string AzureAccount { get; init; } = string.Empty;
    public string AzureContainer { get; init; } = string.Empty;
    public string AzureEndpoint { get; init; } = string.Empty;
    public bool AzureKeySet { get; init; }

    public string NextcloudBaseUrl { get; init; } = string.Empty;
    public string NextcloudUsername { get; init; } = string.Empty;
    public string NextcloudFolder { get; init; } = string.Empty;
    public bool NextcloudPasswordSet { get; init; }

    public bool IsEnabled { get; init; }
    public bool Configured { get; init; }
    public string Source { get; init; } = "none";
}
