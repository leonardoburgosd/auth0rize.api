namespace Auth0rize.Infrastructure.Data.Queries;

public static class MfaQueries
{
    public const string GetByUserIdAndType = @"
        SELECT um.Id, um.UserId, um.MfaType, um.SecretEncrypted,
               um.IsActive, um.IsVerified, um.RegistrationDate
        FROM security.UserMfa um
        WHERE um.UserId = @UserId AND um.MfaType = @MfaType";

    public const string GetActiveByUserId = @"
        SELECT um.Id, um.UserId, um.MfaType, um.SecretEncrypted,
               um.IsActive, um.IsVerified, um.RegistrationDate
        FROM security.UserMfa um
        WHERE um.UserId = @UserId AND um.IsActive = TRUE AND um.IsVerified = TRUE";

    public const string GetAllByUserId = @"
        SELECT um.Id, um.UserId, um.MfaType, um.SecretEncrypted,
               um.IsActive, um.IsVerified, um.RegistrationDate
        FROM security.UserMfa um
        WHERE um.UserId = @UserId";

    public const string GetById = @"
        SELECT um.Id, um.UserId, um.MfaType, um.SecretEncrypted,
               um.IsActive, um.IsVerified, um.RegistrationDate
        FROM security.UserMfa um
        WHERE um.Id = @Id";

    public const string Create = @"
        INSERT INTO security.UserMfa
            (UserId, MfaType, SecretEncrypted, IsActive, IsVerified)
        VALUES
            (@UserId, @MfaType, @SecretEncrypted, @IsActive, @IsVerified)
        RETURNING Id";

    public const string Activate = @"
        UPDATE security.UserMfa
        SET IsActive = TRUE, IsVerified = TRUE, DateUpdate = NOW()
        WHERE Id = @Id";

    public const string Deactivate = @"
        UPDATE security.UserMfa
        SET IsActive = FALSE, DateUpdate = NOW()
        WHERE Id = @Id";

    public const string Delete = @"
        DELETE FROM security.UserMfa
        WHERE Id = @Id";

    public const string CreateChallenge = @"
        INSERT INTO security.MfaChallenge
            (Id, UserId, UserMfaId, ExpirationDate)
        VALUES
            (@Id, @UserId, @UserMfaId, @ExpirationDate)";

    public const string GetChallenge = @"
        SELECT mc.Id, mc.UserId, mc.UserMfaId, mc.CodeHash,
               mc.ExpirationDate, mc.Attempts, mc.UsedDate, mc.RegistrationDate
        FROM security.MfaChallenge mc
        WHERE mc.Id = @Id";

    public const string IncrementAttempts = @"
        UPDATE security.MfaChallenge
        SET Attempts = Attempts + 1
        WHERE Id = @Id
        RETURNING Id, Attempts";

    public const string MarkChallengeUsed = @"
        UPDATE security.MfaChallenge
        SET UsedDate = NOW()
        WHERE Id = @Id";

    public const string DeleteExpiredChallenges = @"
        DELETE FROM security.MfaChallenge
        WHERE ExpirationDate < NOW()";

    public const string GetActiveChallenge = @"
        SELECT mc.Id, mc.UserId, mc.UserMfaId, mc.CodeHash,
               mc.ExpirationDate, mc.Attempts, mc.UsedDate
        FROM security.MfaChallenge mc
        WHERE mc.UserId = @UserId
          AND mc.UsedDate IS NULL
          AND mc.ExpirationDate > NOW()
        ORDER BY mc.RegistrationDate DESC
        LIMIT 1";
}
