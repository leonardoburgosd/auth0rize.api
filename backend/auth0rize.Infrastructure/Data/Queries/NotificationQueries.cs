namespace Auth0rize.Infrastructure.Data.Queries;

public static class NotificationQueries
{
    private const string LoginNotificationColumns = @"
               ae.Id AS ""Id"", ae.UserId AS ""UserId"",
               ae.EventType AS ""EventType"", ae.IpAddress AS ""IpAddress"", ae.RegistrationDate AS ""RegistrationDate"",
               u.Email AS ""UserEmail"", u.UserName AS ""UserName"",
               COALESCE(NULLIF(TRIM(CONCAT_WS(' ', u.FirstName, u.LastName)), ''), u.UserName, '') AS ""UserFullName"",
               COALESCE(ut.Code, 'USER') AS ""UserTypeCode"",
               a.Name AS ""ApplicationName"", a.ClientId AS ""ApplicationClientId"",
               d.Name AS ""DomainName"", c.Name AS ""CompanyName"",
               CASE
                   WHEN a.Id IS NULL THEN 'UNKNOWN'
                   WHEN LOWER(a.ClientId) = 'auth0rize-dashboard' THEN 'PLATFORM'
                   ELSE 'APPLICATION'
               END AS ""Source"",
               COALESCE((
                   SELECT array_agg(ud.DomainId)
                   FROM security.""userdomain"" ud
                   WHERE ud.UserId = ae.UserId
                     AND ud.IsActive = TRUE
                     AND ud.IsDeleted = FALSE
               ), ARRAY[]::BIGINT[]) AS ""DomainIds""";

    private const string LoginNotificationJoins = @"
        FROM history.AuthenticationEvent ae
        LEFT JOIN security.""user"" u ON u.Id = ae.UserId
        LEFT JOIN security.UserType ut ON ut.Id = u.UserTypeId
        LEFT JOIN application.Application a ON a.Id = ae.ApplicationId
        LEFT JOIN security.Domain d ON d.Id = ae.DomainId
        LEFT JOIN organization.Company c ON c.Id = ae.CompanyId";

    /// <summary>El superadministrador ve todo; el administrador solo los ingresos de usuarios de sus dominios.</summary>
    private const string ScopePredicate = @"
          AND (CAST(@AllDomains AS BOOLEAN) = TRUE OR EXISTS (
                  SELECT 1
                  FROM security.""userdomain"" scopeUd
                  WHERE scopeUd.UserId = ae.UserId
                    AND scopeUd.IsActive = TRUE
                    AND scopeUd.IsDeleted = FALSE
                    AND scopeUd.DomainId = ANY(@DomainIds)
              ))";

    public const string GetLoginNotifications = @"
        SELECT" + LoginNotificationColumns + @"
        " + LoginNotificationJoins + @"
        WHERE ae.EventType IN ('LOGIN_SUCCESS', 'LOGIN_FAILED', 'LOGOUT')" + ScopePredicate + @"
        ORDER BY ae.RegistrationDate DESC
        LIMIT @Limit";

    public const string GetLoginNotificationsPaged = @"
        SELECT" + LoginNotificationColumns + @"
        " + LoginNotificationJoins + @"
        WHERE ae.EventType IN ('LOGIN_SUCCESS', 'LOGIN_FAILED', 'LOGOUT')" + ScopePredicate + @"
        ORDER BY ae.RegistrationDate DESC
        LIMIT @PageSize OFFSET @Offset";

    public const string GetLoginNotificationById = @"
        SELECT" + LoginNotificationColumns + @"
        " + LoginNotificationJoins + @"
        WHERE ae.Id = @Id";

    public const string CountLoginNotificationsSince = @"
        SELECT COUNT(*)
        FROM history.AuthenticationEvent ae
        WHERE ae.EventType IN ('LOGIN_SUCCESS', 'LOGIN_FAILED', 'LOGOUT')
          AND (CAST(@Since AS TIMESTAMPTZ) IS NULL OR ae.RegistrationDate > CAST(@Since AS TIMESTAMPTZ))" + ScopePredicate;

    public const string CountLoginNotifications = @"
        SELECT COUNT(*)
        FROM history.AuthenticationEvent ae
        WHERE ae.EventType IN ('LOGIN_SUCCESS', 'LOGIN_FAILED', 'LOGOUT')" + ScopePredicate;

    public const string GetUserDomainIds = @"
        SELECT DISTINCT ud.DomainId
        FROM security.""userdomain"" ud
        WHERE ud.UserId = @UserId
          AND ud.IsActive = TRUE
          AND ud.IsDeleted = FALSE";
}
