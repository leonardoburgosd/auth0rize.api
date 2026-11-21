namespace Auth0rize.Infrastructure.AI;

public interface IAiConfigService
{
    AiConfigResponse Get();
    bool IsConfigured();
    AiSettings? GetEffectiveSettings();
    AiSettings? GetStoredSettings();
    Task SaveAsync(AiConfigRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(CancellationToken cancellationToken = default);
}
