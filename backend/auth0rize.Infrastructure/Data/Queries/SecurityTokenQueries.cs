namespace Auth0rize.Infrastructure.Data.Queries;

public static class SecurityTokenQueries
{
    public const string GetById = @"
        SELECT st.Id, st.UserId, st.TokenHash, st.TokenType,
               st.ExpirationDate, st.UsedDate, st.Attempts, st.RegistrationDate
        FROM security.SecurityToken st
        WHERE st.Id = @Id";

    public const string GetByUserIdAndType = @"
        SELECT st.Id, st.UserId, st.TokenHash, st.TokenType,
               st.ExpirationDate, st.UsedDate, st.Attempts, st.RegistrationDate
        FROM security.SecurityToken st
        WHERE st.UserId = @UserId AND st.TokenType = @TokenType
          AND st.UsedDate IS NULL AND st.ExpirationDate > NOW()
        ORDER BY st.RegistrationDate DESC";

    public const string Create = @"
        INSERT INTO security.SecurityToken
            (UserId, TokenHash, TokenType, ExpirationDate)
        VALUES
            (@UserId, @TokenHash, @TokenType, @ExpirationDate)
        RETURNING Id";

    public const string MarkUsed = @"
        UPDATE security.SecurityToken
        SET UsedDate = NOW()
        WHERE Id = @Id";

    public const string IncrementAttempts = @"
        UPDATE security.SecurityToken
        SET Attempts = Attempts + 1
        WHERE Id = @Id";

    public const string InvalidateByUserAndType = @"
        UPDATE security.SecurityToken
        SET UsedDate = NOW()
        WHERE UserId = @UserId AND TokenType = @TokenType AND UsedDate IS NULL";

    public const string GetValidToken = @"
        SELECT st.Id, st.UserId, st.TokenHash, st.TokenType,
               st.ExpirationDate, st.UsedDate, st.Attempts
        FROM security.SecurityToken st
        WHERE st.UserId = @UserId
          AND st.TokenType = @TokenType
          AND st.UsedDate IS NULL
          AND st.ExpirationDate > NOW()
        ORDER BY st.RegistrationDate DESC
        LIMIT 1";

    public const string DeleteExpired = @"
        DELETE FROM security.SecurityToken
        WHERE ExpirationDate < NOW()";

    public const string GetValidByHash = @"
        SELECT st.Id, st.UserId, st.TokenHash, st.TokenType,
               st.ExpirationDate, st.UsedDate, st.Attempts
        FROM security.SecurityToken st
        WHERE st.TokenHash = @TokenHash
          AND st.UsedDate IS NULL
          AND st.ExpirationDate > NOW()
        LIMIT 1";
}
