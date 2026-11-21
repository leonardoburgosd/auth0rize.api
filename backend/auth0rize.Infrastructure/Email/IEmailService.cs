namespace Auth0rize.Infrastructure.Email;

public interface IEmailService
{
    Task SendAsync(string to, string subject, string htmlBody, CancellationToken cancellationToken = default);
    Task SendAsync(string to, string subject, string htmlBody, string? fromAddress, CancellationToken cancellationToken = default);
}
