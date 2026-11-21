namespace Auth0rize.Infrastructure.Data.Queries;

public static class AuthorizationCodeQueries
{
    public const string GetById = @"
        SELECT ac.Id, ac.CodeHash, ac.UserId, ac.ApplicationId,
               ac.RedirectUri, ac.CodeChallenge, ac.CodeChallengeMethod,
               ac.Scope, ac.ExpirationDate, ac.UsedDate, ac.RegistrationDate
        FROM application.AuthorizationCode ac
        WHERE ac.Id = @Id";

    public const string GetByHash = @"
        SELECT ac.Id, ac.CodeHash, ac.UserId, ac.ApplicationId,
               ac.RedirectUri, ac.CodeChallenge, ac.CodeChallengeMethod,
               ac.Scope, ac.ExpirationDate, ac.UsedDate, ac.RegistrationDate
        FROM application.AuthorizationCode ac
        WHERE ac.CodeHash = @CodeHash AND ac.UsedDate IS NULL
          AND ac.ExpirationDate > NOW()";

    public const string Create = @"
        INSERT INTO application.AuthorizationCode
            (Id, CodeHash, UserId, ApplicationId, RedirectUri,
             CodeChallenge, CodeChallengeMethod, Scope, ExpirationDate)
        VALUES
            (@Id, @CodeHash, @UserId, @ApplicationId, @RedirectUri,
             @CodeChallenge, @CodeChallengeMethod, @Scope, @ExpirationDate)";

    public const string MarkUsed = @"
        UPDATE application.AuthorizationCode
        SET UsedDate = NOW()
        WHERE Id = @Id";

    public const string DeleteExpired = @"
        DELETE FROM application.AuthorizationCode
        WHERE ExpirationDate < NOW()";

    public const string GetValidByUserAndApp = @"
        SELECT ac.Id, ac.CodeHash, ac.UserId, ac.ApplicationId,
               ac.RedirectUri, ac.ExpirationDate
        FROM application.AuthorizationCode ac
        WHERE ac.UserId = @UserId AND ac.ApplicationId = @ApplicationId
          AND ac.UsedDate IS NULL AND ac.ExpirationDate > NOW()
        ORDER BY ac.RegistrationDate DESC
        LIMIT 1";
}
