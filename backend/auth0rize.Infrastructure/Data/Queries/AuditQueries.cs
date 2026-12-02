namespace Auth0rize.Infrastructure.Data.Queries;

public static class AuditQueries
{
    public const string InsertAuthenticationEvent = @"
        INSERT INTO history.AuthenticationEvent
            (UserId, ApplicationId, DomainId, CompanyId, EventType, Success,
             IpAddress, UserAgent, FailureReason)
        VALUES
            (@UserId, @ApplicationId, @DomainId, @CompanyId, @EventType, @Success,
             @IpAddress, @UserAgent, @FailureReason)
        RETURNING Id";

    public const string InsertAdministrativeEvent = @"
        INSERT INTO history.AdministrativeEvent
            (UserId, DomainId, CompanyId, ApplicationId, TargetUserId,
             EventType, EntityType, EntityId, Description, IpAddress, UserAgent)
        VALUES
            (@UserId, @DomainId, @CompanyId, @ApplicationId, @TargetUserId,
             @EventType, @EntityType, @EntityId, @Description, @IpAddress, @UserAgent)";

    public const string GetAuthenticationEvents = @"
        SELECT ae.Id AS ""Id"", ae.UserId AS ""UserId"", ae.ApplicationId AS ""ApplicationId"",
               ae.DomainId AS ""DomainId"", ae.CompanyId AS ""CompanyId"",
               ae.EventType AS ""EventType"", ae.Success AS ""Success"",
               ae.IpAddress AS ""IpAddress"", ae.UserAgent AS ""UserAgent"",
               ae.FailureReason AS ""FailureReason"", ae.RegistrationDate AS ""RegistrationDate"",
               u.Email AS ""UserEmail"", u.UserName AS ""UserName"",
               COALESCE(NULLIF(TRIM(CONCAT_WS(' ', u.FirstName, u.LastName)), ''), u.UserName, '') AS ""UserFullName"",
               a.Name AS ""ApplicationName"", a.ClientId AS ""ApplicationClientId"",
               d.Name AS ""DomainName"", c.Name AS ""CompanyName"",
               CASE
                   WHEN a.Id IS NULL THEN 'UNKNOWN'
                   WHEN LOWER(a.ClientId) = 'auth0rize-dashboard' THEN 'PLATFORM'
                   ELSE 'APPLICATION'
               END AS ""Source""
        FROM history.AuthenticationEvent ae
        LEFT JOIN security.""user"" u ON u.Id = ae.UserId
        LEFT JOIN application.Application a ON a.Id = ae.ApplicationId
        LEFT JOIN security.Domain d ON d.Id = ae.DomainId
        LEFT JOIN organization.Company c ON c.Id = ae.CompanyId
        WHERE (@UserId IS NULL OR ae.UserId = @UserId)
          AND (@ApplicationId IS NULL OR ae.ApplicationId = @ApplicationId)
          AND (@DomainId IS NULL OR ae.DomainId = @DomainId)
          AND (@EventType IS NULL OR ae.EventType = @EventType)
          AND (@Success IS NULL OR ae.Success = @Success)
          AND (CAST(@OnlySessions AS BOOLEAN) = FALSE OR ae.EventType IN ('LOGIN_SUCCESS', 'LOGIN_FAILED'))
          AND (@Source IS NULL OR
               (CAST(@Source AS TEXT) = 'PLATFORM' AND LOWER(a.ClientId) = 'auth0rize-dashboard') OR
               (CAST(@Source AS TEXT) = 'APPLICATION' AND a.Id IS NOT NULL AND LOWER(a.ClientId) <> 'auth0rize-dashboard') OR
               (CAST(@Source AS TEXT) = 'UNKNOWN' AND a.Id IS NULL))
          AND (CAST(@SearchPattern AS TEXT) IS NULL OR
               u.Email ILIKE CAST(@SearchPattern AS TEXT) OR
               u.UserName ILIKE CAST(@SearchPattern AS TEXT) OR
               CONCAT_WS(' ', u.FirstName, u.LastName) ILIKE CAST(@SearchPattern AS TEXT) OR
               a.Name ILIKE CAST(@SearchPattern AS TEXT) OR
               ae.IpAddress ILIKE CAST(@SearchPattern AS TEXT))
          AND (CAST(@StartDate AS TIMESTAMPTZ) IS NULL OR ae.RegistrationDate >= CAST(@StartDate AS TIMESTAMPTZ))
          AND (CAST(@EndDate AS TIMESTAMPTZ) IS NULL OR ae.RegistrationDate <= CAST(@EndDate AS TIMESTAMPTZ))
        ORDER BY ae.RegistrationDate DESC
        LIMIT @PageSize OFFSET @Offset";

    public const string GetAuthenticationEventById = @"
        SELECT ae.Id AS ""Id"", ae.UserId AS ""UserId"", ae.ApplicationId AS ""ApplicationId"",
               ae.DomainId AS ""DomainId"", ae.CompanyId AS ""CompanyId"",
               ae.EventType AS ""EventType"", ae.Success AS ""Success"",
               ae.IpAddress AS ""IpAddress"", ae.UserAgent AS ""UserAgent"",
               ae.FailureReason AS ""FailureReason"", ae.RegistrationDate AS ""RegistrationDate"",
               u.Email AS ""UserEmail"", u.UserName AS ""UserName"",
               COALESCE(NULLIF(TRIM(CONCAT_WS(' ', u.FirstName, u.LastName)), ''), u.UserName, '') AS ""UserFullName"",
               a.Name AS ""ApplicationName"", a.ClientId AS ""ApplicationClientId"",
               d.Name AS ""DomainName"", c.Name AS ""CompanyName"",
               CASE
                   WHEN a.Id IS NULL THEN 'UNKNOWN'
                   WHEN LOWER(a.ClientId) = 'auth0rize-dashboard' THEN 'PLATFORM'
                   ELSE 'APPLICATION'
               END AS ""Source""
        FROM history.AuthenticationEvent ae
        LEFT JOIN security.""user"" u ON u.Id = ae.UserId
        LEFT JOIN application.Application a ON a.Id = ae.ApplicationId
        LEFT JOIN security.Domain d ON d.Id = ae.DomainId
        LEFT JOIN organization.Company c ON c.Id = ae.CompanyId
        WHERE ae.Id = @Id";

    public const string CountAuthenticationEvents = @"
        SELECT COUNT(*)
        FROM history.AuthenticationEvent ae
        LEFT JOIN security.""user"" u ON u.Id = ae.UserId
        LEFT JOIN application.Application a ON a.Id = ae.ApplicationId
        WHERE (@UserId IS NULL OR ae.UserId = @UserId)
          AND (@ApplicationId IS NULL OR ae.ApplicationId = @ApplicationId)
          AND (@DomainId IS NULL OR ae.DomainId = @DomainId)
          AND (@EventType IS NULL OR ae.EventType = @EventType)
          AND (@Success IS NULL OR ae.Success = @Success)
          AND (CAST(@OnlySessions AS BOOLEAN) = FALSE OR ae.EventType IN ('LOGIN_SUCCESS', 'LOGIN_FAILED'))
          AND (@Source IS NULL OR
               (CAST(@Source AS TEXT) = 'PLATFORM' AND LOWER(a.ClientId) = 'auth0rize-dashboard') OR
               (CAST(@Source AS TEXT) = 'APPLICATION' AND a.Id IS NOT NULL AND LOWER(a.ClientId) <> 'auth0rize-dashboard') OR
               (CAST(@Source AS TEXT) = 'UNKNOWN' AND a.Id IS NULL))
          AND (CAST(@SearchPattern AS TEXT) IS NULL OR
               u.Email ILIKE CAST(@SearchPattern AS TEXT) OR
               u.UserName ILIKE CAST(@SearchPattern AS TEXT) OR
               CONCAT_WS(' ', u.FirstName, u.LastName) ILIKE CAST(@SearchPattern AS TEXT) OR
               a.Name ILIKE CAST(@SearchPattern AS TEXT) OR
               ae.IpAddress ILIKE CAST(@SearchPattern AS TEXT))
          AND (CAST(@StartDate AS TIMESTAMPTZ) IS NULL OR ae.RegistrationDate >= CAST(@StartDate AS TIMESTAMPTZ))
          AND (CAST(@EndDate AS TIMESTAMPTZ) IS NULL OR ae.RegistrationDate <= CAST(@EndDate AS TIMESTAMPTZ))";

    public const string GetSessionsByDay = @"
        SELECT d AS ""Date"", COUNT(ae.Id)::int AS ""Count""
        FROM generate_series(
                 date_trunc('day', NOW()) - INTERVAL '6 days',
                 date_trunc('day', NOW()),
                 INTERVAL '1 day') AS d
        LEFT JOIN history.AuthenticationEvent ae
               ON ae.RegistrationDate >= d
              AND ae.RegistrationDate < d + INTERVAL '1 day'
              AND ae.EventType IN ('LOGIN_SUCCESS', 'LOGIN_FAILED')
        GROUP BY d
        ORDER BY d";

    public const string GetSessionsByMonth = @"
        SELECT m AS ""Date"", COUNT(ae.Id)::int AS ""Count""
        FROM generate_series(
                 date_trunc('month', NOW()) - INTERVAL '6 months',
                 date_trunc('month', NOW()),
                 INTERVAL '1 month') AS m
        LEFT JOIN history.AuthenticationEvent ae
               ON ae.RegistrationDate >= m
              AND ae.RegistrationDate < m + INTERVAL '1 month'
              AND ae.EventType IN ('LOGIN_SUCCESS', 'LOGIN_FAILED')
        GROUP BY m
        ORDER BY m";

    public const string GetUsersByMonth = @"
        SELECT m AS ""Date"", COUNT(u.Id)::int AS ""Count""
        FROM generate_series(
                 date_trunc('month', NOW()) - INTERVAL '6 months',
                 date_trunc('month', NOW()),
                 INTERVAL '1 month') AS m
        LEFT JOIN security.""user"" u
               ON u.RegistrationDate >= m
              AND u.RegistrationDate < m + INTERVAL '1 month'
              AND u.IsDeleted = false
        GROUP BY m
        ORDER BY m";

    public const string GetAdministrativeEvents = @"
        SELECT ae.Id, ae.UserId, ae.DomainId, ae.CompanyId, ae.ApplicationId,
               ae.TargetUserId, ae.EventType, ae.EntityType, ae.EntityId,
               ae.Description, ae.IpAddress, ae.UserAgent, ae.RegistrationDate
        FROM history.AdministrativeEvent ae
        WHERE (@UserId IS NULL OR ae.UserId = @UserId)
          AND (@TargetUserId IS NULL OR ae.TargetUserId = @TargetUserId)
          AND (@DomainId IS NULL OR ae.DomainId = @DomainId)
          AND (@CompanyId IS NULL OR ae.CompanyId = @CompanyId)
          AND (CAST(@StartDate AS TIMESTAMPTZ) IS NULL OR ae.RegistrationDate >= CAST(@StartDate AS TIMESTAMPTZ))
          AND (CAST(@EndDate AS TIMESTAMPTZ) IS NULL OR ae.RegistrationDate <= CAST(@EndDate AS TIMESTAMPTZ))
        ORDER BY ae.RegistrationDate DESC
        LIMIT @PageSize OFFSET @Offset";

    public const string CountAdministrativeEvents = @"
        SELECT COUNT(*)
        FROM history.AdministrativeEvent ae
        WHERE (@UserId IS NULL OR ae.UserId = @UserId)
          AND (@TargetUserId IS NULL OR ae.TargetUserId = @TargetUserId)
          AND (@DomainId IS NULL OR ae.DomainId = @DomainId)
          AND (@CompanyId IS NULL OR ae.CompanyId = @CompanyId)
          AND (CAST(@StartDate AS TIMESTAMPTZ) IS NULL OR ae.RegistrationDate >= CAST(@StartDate AS TIMESTAMPTZ))
          AND (CAST(@EndDate AS TIMESTAMPTZ) IS NULL OR ae.RegistrationDate <= CAST(@EndDate AS TIMESTAMPTZ))";

    public const string GetAuthenticationEventsByUserId = @"
        SELECT ae.Id, ae.EventType, ae.Success, ae.IpAddress,
               ae.FailureReason, ae.RegistrationDate
        FROM history.AuthenticationEvent ae
        WHERE ae.UserId = @UserId
        ORDER BY ae.RegistrationDate DESC
        LIMIT @PageSize OFFSET @Offset";
    public const string GetAdministrativeEventsByUserId = @"
        SELECT ae.Id, ae.EventType, ae.EntityType, ae.EntityId,
               ae.Description, ae.IpAddress, ae.RegistrationDate
        FROM history.AdministrativeEvent ae
        WHERE ae.UserId = @UserId
        ORDER BY ae.RegistrationDate DESC
        LIMIT @PageSize OFFSET @Offset";
}
