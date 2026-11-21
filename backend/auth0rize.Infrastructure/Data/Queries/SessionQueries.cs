namespace Auth0rize.Infrastructure.Data.Queries;

public static class SessionQueries
{
    public const string GetById = @"
        SELECT us.Id, us.UserId, us.ApplicationId, us.SessionTokenHash,
               us.RefreshTokenHash, us.IpAddress, us.UserAgent,
               us.CreatedDate, us.LastActivityDate, us.ExpirationDate,
               us.RevokedDate, us.IsActive
        FROM security.UserSession us
        WHERE us.Id = @Id";

    public const string GetByUserId = @"
        SELECT us.Id, us.UserId, us.ApplicationId, us.SessionTokenHash,
               us.IpAddress, us.UserAgent, us.CreatedDate,
               us.LastActivityDate, us.ExpirationDate, us.IsActive
        FROM security.UserSession us
        WHERE us.UserId = @UserId AND us.IsActive = TRUE
        ORDER BY us.LastActivityDate DESC";

    public const string GetActiveByUserIdAndApp = @"
        SELECT us.Id, us.UserId, us.ApplicationId, us.SessionTokenHash,
               us.IpAddress, us.UserAgent, us.CreatedDate,
               us.LastActivityDate, us.ExpirationDate, us.IsActive
        FROM security.UserSession us
        WHERE us.UserId = @UserId AND us.ApplicationId = @ApplicationId
          AND us.IsActive = TRUE
        ORDER BY us.LastActivityDate DESC
        LIMIT 1";

    public const string Create = @"
        INSERT INTO security.UserSession
            (Id, UserId, ApplicationId, SessionTokenHash, RefreshTokenHash,
             IpAddress, UserAgent, ExpirationDate)
        VALUES
            (@Id, @UserId, @ApplicationId, @SessionTokenHash, @RefreshTokenHash,
             @IpAddress, @UserAgent, @ExpirationDate)";

    public const string UpdateLastActivity = @"
        UPDATE security.UserSession
        SET LastActivityDate = NOW()
        WHERE Id = @Id AND IsActive = TRUE";

    public const string Revoke = @"
        UPDATE security.UserSession
        SET IsActive = FALSE, RevokedDate = NOW()
        WHERE Id = @Id AND IsActive = TRUE";

    public const string RevokeAllByUserId = @"
        UPDATE security.UserSession
        SET IsActive = FALSE, RevokedDate = NOW()
        WHERE UserId = @UserId AND IsActive = TRUE";

    public const string RevokeAllByUserIdAndApp = @"
        UPDATE security.UserSession
        SET IsActive = FALSE, RevokedDate = NOW()
        WHERE UserId = @UserId AND ApplicationId = @ApplicationId AND IsActive = TRUE";

    public const string DeleteExpired = @"
        DELETE FROM security.UserSession
        WHERE ExpirationDate < NOW() AND IsActive = FALSE";

    public const string ExistsActiveByUserId = @"
        SELECT COUNT(1)
        FROM security.UserSession
        WHERE UserId = @UserId AND IsActive = TRUE";
}
