namespace Auth0rize.Infrastructure.AI;

public interface IAiChatService
{
    Task<string> CompleteAsync(string prompt, CancellationToken cancellationToken = default);
}
