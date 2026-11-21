namespace Auth0rize.Infrastructure.Email;

public interface IEmailConfigService
{
    EmailConfigResponse Get();
    bool IsConfigured();
    EmailSettings? GetEffectiveSettings();
    Task SaveAsync(EmailConfigRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(CancellationToken cancellationToken = default);
}
