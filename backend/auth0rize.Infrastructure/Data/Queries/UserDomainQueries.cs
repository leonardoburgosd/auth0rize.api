namespace Auth0rize.Infrastructure.Data.Queries;

public static class UserDomainQueries
{
    public const string GetById = @"
        SELECT ud.UserId, ud.DomainId, ud.RoleId, ud.IsActive,
               ud.RegistrationDate
        FROM security.UserDomain ud
        WHERE ud.UserId = @UserId AND ud.DomainId = @DomainId AND ud.IsDeleted = FALSE";

    public const string GetByUserId = @"
        SELECT ud.UserId, ud.DomainId, ud.RoleId, ud.IsActive,
               d.Code AS DomainCode, d.Name AS DomainName,
               r.Code AS RoleCode, r.Name AS RoleName
        FROM security.UserDomain ud
        INNER JOIN security.Domain d ON d.Id = ud.DomainId
        INNER JOIN security.Role r ON r.Id = ud.RoleId
        WHERE ud.UserId = @UserId AND ud.IsDeleted = FALSE AND ud.IsActive = TRUE";

    public const string GetByDomainId = @"
        SELECT ud.UserId, ud.DomainId, ud.RoleId, ud.IsActive,
               u.Email, u.UserName, u.FirstName, u.LastName,
               r.Code AS RoleCode, r.Name AS RoleName
        FROM security.UserDomain ud
        INNER JOIN security.user u ON u.Id = ud.UserId
        INNER JOIN security.Role r ON r.Id = ud.RoleId
        WHERE ud.DomainId = @DomainId AND ud.IsDeleted = FALSE AND ud.IsActive = TRUE";

    public const string Create = @"
        INSERT INTO security.UserDomain
            (UserId, DomainId, RoleId, IsActive, UserRegistration)
        VALUES
            (@UserId, @DomainId, @RoleId, @IsActive, @UserRegistration)";

    public const string UpdateRole = @"
        UPDATE security.UserDomain
        SET RoleId = @RoleId, UserUpdate = @UserUpdate, DateUpdate = NOW()
        WHERE UserId = @UserId AND DomainId = @DomainId AND IsDeleted = FALSE";

    public const string SoftDelete = @"
        UPDATE security.UserDomain
        SET IsDeleted = TRUE, IsActive = FALSE,
            DateDeleted = NOW(), UserDeleted = @UserDeleted
        WHERE UserId = @UserId AND DomainId = @DomainId AND IsDeleted = FALSE";

    public const string Exists = @"
        SELECT COUNT(1)
        FROM security.UserDomain
        WHERE UserId = @UserId AND DomainId = @DomainId AND IsDeleted = FALSE";

    public const string GetPagedByDomainId = @"
        SELECT ud.UserId, ud.DomainId, ud.RoleId, ud.IsActive,
               u.Email, u.FirstName, u.LastName,
               r.Code AS RoleCode
        FROM security.UserDomain ud
        INNER JOIN security.user u ON u.Id = ud.UserId
        INNER JOIN security.Role r ON r.Id = ud.RoleId
        WHERE ud.DomainId = @DomainId AND ud.IsDeleted = FALSE
        ORDER BY u.Email
        LIMIT @PageSize OFFSET @Offset";

    public const string CountPagedByDomainId = @"
        SELECT COUNT(*)
        FROM security.UserDomain ud
        WHERE ud.DomainId = @DomainId AND ud.IsDeleted = FALSE";

    public const string HasDomainAccess = @"
        SELECT COUNT(1)
        FROM security.UserDomain ud
        WHERE ud.UserId = @UserId AND ud.DomainId = @DomainId
          AND ud.IsActive = TRUE AND ud.IsDeleted = FALSE";
}
