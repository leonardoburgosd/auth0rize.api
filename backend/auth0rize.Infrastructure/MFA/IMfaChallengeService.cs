namespace Auth0rize.Infrastructure.MFA;

public interface IMfaChallengeService
{
    Task<Guid> CreateChallengeAsync(long userId, long userMfaId, TimeSpan expiration, CancellationToken cancellationToken = default);
    Task<bool> ValidateAttemptAsync(Guid challengeId, CancellationToken cancellationToken = default);
    Task<(bool IsValid, bool IsLockedOut)> ValidateCodeAsync(Guid challengeId, string codeHash, int maxAttempts, CancellationToken cancellationToken = default);
}
