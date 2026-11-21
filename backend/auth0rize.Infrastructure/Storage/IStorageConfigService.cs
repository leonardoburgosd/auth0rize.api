namespace Auth0rize.Infrastructure.Storage;

public interface IStorageConfigService
{
    StorageConfigResponse Get();
    bool IsConfigured();
    StorageSettings? GetEffectiveSettings();
    Task SaveAsync(StorageConfigRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(CancellationToken cancellationToken = default);
}
