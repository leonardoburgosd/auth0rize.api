namespace Auth0rize.Infrastructure.Data.Queries;

public static class UserApplicationQueries
{
    public const string GetById = @"
        SELECT ua.UserId, ua.ApplicationId, ua.IsActive, ua.AccessLevel,
               ua.RegistrationDate
        FROM security.UserApplication ua
        WHERE ua.UserId = @UserId AND ua.ApplicationId = @ApplicationId AND ua.IsDeleted = FALSE";

    public const string GetByUserId = @"
        SELECT ua.UserId, ua.ApplicationId, ua.IsActive, ua.AccessLevel,
               a.Code AS ApplicationCode, a.Name AS ApplicationName
        FROM security.UserApplication ua
        INNER JOIN application.Application a ON a.Id = ua.ApplicationId
        WHERE ua.UserId = @UserId AND ua.IsDeleted = FALSE AND ua.IsActive = TRUE";

    public const string GetByApplicationId = @"
        SELECT ua.UserId, ua.ApplicationId, ua.IsActive, ua.AccessLevel,
               u.Email, u.FirstName, u.LastName
        FROM security.UserApplication ua
        INNER JOIN security.user u ON u.Id = ua.UserId
        WHERE ua.ApplicationId = @ApplicationId AND ua.IsDeleted = FALSE AND ua.IsActive = TRUE";

    public const string Create = @"
        INSERT INTO security.UserApplication
            (UserId, ApplicationId, IsActive, AccessLevel, UserRegistration)
        VALUES
            (@UserId, @ApplicationId, @IsActive, @AccessLevel, @UserRegistration)";

    public const string UpdateAccessLevel = @"
        UPDATE security.UserApplication
        SET AccessLevel = @AccessLevel, UserUpdate = @UserUpdate, DateUpdate = NOW()
        WHERE UserId = @UserId AND ApplicationId = @ApplicationId AND IsDeleted = FALSE";

    public const string SoftDelete = @"
        UPDATE security.UserApplication
        SET IsDeleted = TRUE, IsActive = FALSE,
            DateDeleted = NOW(), UserDeleted = @UserDeleted
        WHERE UserId = @UserId AND ApplicationId = @ApplicationId AND IsDeleted = FALSE";

    public const string Exists = @"
        SELECT COUNT(1)
        FROM security.UserApplication
        WHERE UserId = @UserId AND ApplicationId = @ApplicationId AND IsDeleted = FALSE";

    public const string HasApplicationAccess = @"
        SELECT COUNT(1)
        FROM security.UserApplication ua
        WHERE ua.UserId = @UserId AND ua.ApplicationId = @ApplicationId
          AND ua.IsActive = TRUE AND ua.IsDeleted = FALSE";

    public const string GetPagedByApplicationId = @"
        SELECT ua.UserId, ua.ApplicationId, ua.AccessLevel, ua.IsActive,
               u.Email, u.FirstName, u.LastName
        FROM security.UserApplication ua
        INNER JOIN security.user u ON u.Id = ua.UserId
        WHERE ua.ApplicationId = @ApplicationId AND ua.IsDeleted = FALSE
        ORDER BY u.Email
        LIMIT @PageSize OFFSET @Offset";

    public const string CountPagedByApplicationId = @"
        SELECT COUNT(*)
        FROM security.UserApplication ua
        WHERE ua.ApplicationId = @ApplicationId AND ua.IsDeleted = FALSE";

    public const string RevokeAllByUserId = @"
        UPDATE security.UserApplication
        SET IsActive = FALSE, IsDeleted = TRUE,
            DateDeleted = NOW(), UserDeleted = @UserDeleted
        WHERE UserId = @UserId AND IsDeleted = FALSE";
}
