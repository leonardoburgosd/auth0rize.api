using Dapper;
using Auth0rize.Infrastructure.Data;
using Auth0rize.Infrastructure.Data.Queries;

namespace Auth0rize.Infrastructure.MFA;

public sealed class MfaChallengeService(IPostgresConnectionFactory db) : IMfaChallengeService
{
    public async Task<Guid> CreateChallengeAsync(long userId, long userMfaId, TimeSpan expiration, CancellationToken cancellationToken = default)
    {
        var challengeId = Guid.NewGuid();
        var expirationDate = DateTime.UtcNow.Add(expiration);

        await using var connection = db.CreateConnection();
        await connection.ExecuteAsync(
            MfaQueries.CreateChallenge,
            new
            {
                Id = challengeId,
                UserId = userId,
                UserMfaId = userMfaId,
                ExpirationDate = expirationDate
            });

        return challengeId;
    }

    public async Task<bool> ValidateAttemptAsync(Guid challengeId, CancellationToken cancellationToken = default)
    {
        await using var connection = db.CreateConnection();
        var result = await connection.QuerySingleOrDefaultAsync<MfaChallengeRecord>(
            MfaQueries.IncrementAttempts,
            new { Id = challengeId });

        return result is not null && result.Attempts <= 3;
    }

    public async Task<(bool IsValid, bool IsLockedOut)> ValidateCodeAsync(Guid challengeId, string codeHash, int maxAttempts, CancellationToken cancellationToken = default)
    {
        await using var connection = db.CreateConnection();
        var challenge = await connection.QuerySingleOrDefaultAsync<MfaChallengeRecord>(
            MfaQueries.GetChallenge,
            new { Id = challengeId });

        if (challenge is null)
            return (false, false);

        if (challenge.UsedDate.HasValue)
            return (false, false);

        if (challenge.ExpirationDate < DateTime.UtcNow)
            return (false, false);

        if (challenge.Attempts >= maxAttempts)
            return (false, true);

        if (challenge.CodeHash != codeHash)
        {
            await connection.ExecuteAsync(
                MfaQueries.IncrementAttempts,
                new { Id = challengeId });
            return (false, false);
        }

        await connection.ExecuteAsync(
            MfaQueries.MarkChallengeUsed,
            new { Id = challengeId });

        return (true, false);
    }
}

internal sealed class MfaChallengeRecord
{
    public Guid Id { get; set; }
    public long UserId { get; set; }
    public long UserMfaId { get; set; }
    public string? CodeHash { get; set; }
    public DateTime ExpirationDate { get; set; }
    public short Attempts { get; set; }
    public DateTime? UsedDate { get; set; }
}
