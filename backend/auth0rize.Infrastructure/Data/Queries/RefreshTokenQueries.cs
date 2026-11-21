namespace Auth0rize.Infrastructure.Data.Queries;

public static class RefreshTokenQueries
{
    public const string GetById = @"
        SELECT rt.Id, rt.TokenHash, rt.UserId, rt.ApplicationId,
               rt.SessionId, rt.Scope, rt.ExpirationDate,
               rt.RevokedDate, rt.ReplacedByTokenId, rt.RegistrationDate
        FROM application.RefreshToken rt
        WHERE rt.Id = @Id";

    public const string GetByHash = @"
        SELECT rt.Id, rt.TokenHash, rt.UserId, rt.ApplicationId,
               rt.SessionId, rt.Scope, rt.ExpirationDate,
               rt.RevokedDate, rt.ReplacedByTokenId, rt.RegistrationDate
        FROM application.RefreshToken rt
        WHERE rt.TokenHash = @TokenHash AND rt.RevokedDate IS NULL
          AND rt.ExpirationDate > NOW()";

    public const string Create = @"
        INSERT INTO application.RefreshToken
            (Id, TokenHash, UserId, ApplicationId, SessionId, Scope, ExpirationDate)
        VALUES
            (@Id, @TokenHash, @UserId, @ApplicationId, @SessionId, @Scope, @ExpirationDate)";

    public const string Revoke = @"
        UPDATE application.RefreshToken
        SET RevokedDate = NOW()
        WHERE Id = @Id AND RevokedDate IS NULL";

    public const string Replace = @"
        UPDATE application.RefreshToken
        SET RevokedDate = NOW(), ReplacedByTokenId = @ReplacedByTokenId
        WHERE Id = @Id AND RevokedDate IS NULL";

    public const string RevokeAllByUserId = @"
        UPDATE application.RefreshToken
        SET RevokedDate = NOW()
        WHERE UserId = @UserId AND RevokedDate IS NULL";

    public const string RevokeAllBySessionId = @"
        UPDATE application.RefreshToken
        SET RevokedDate = NOW()
        WHERE SessionId = @SessionId AND RevokedDate IS NULL";

    public const string DeleteExpired = @"
        DELETE FROM application.RefreshToken
        WHERE ExpirationDate < NOW() AND RevokedDate IS NOT NULL";

    public const string ExistsValidByUserAndApp = @"
        SELECT COUNT(1)
        FROM application.RefreshToken
        WHERE UserId = @UserId AND ApplicationId = @ApplicationId
          AND RevokedDate IS NULL AND ExpirationDate > NOW()";
}
