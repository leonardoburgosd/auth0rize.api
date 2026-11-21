namespace Auth0rize.Infrastructure.Data.Queries;

public static class UserCompanyQueries
{
    public const string GetById = @"
        SELECT uc.UserId, uc.CompanyId, uc.RoleId, uc.AccessLevel, uc.IsActive,
               uc.RegistrationDate
        FROM security.UserCompany uc
        WHERE uc.UserId = @UserId AND uc.CompanyId = @CompanyId AND uc.IsDeleted = FALSE";

    public const string GetByUserId = @"
        SELECT uc.UserId, uc.CompanyId, uc.RoleId, uc.AccessLevel, uc.IsActive,
               c.Code AS CompanyCode, c.Name AS CompanyName, c.DomainId,
               r.Code AS RoleCode, r.Name AS RoleName
        FROM security.UserCompany uc
        INNER JOIN organization.Company c ON c.Id = uc.CompanyId
        LEFT JOIN security.Role r ON r.Id = uc.RoleId
        WHERE uc.UserId = @UserId AND uc.IsDeleted = FALSE AND uc.IsActive = TRUE";

    public const string GetByCompanyId = @"
        SELECT uc.UserId, uc.CompanyId, uc.RoleId, uc.AccessLevel, uc.IsActive,
               u.Email, u.FirstName, u.LastName,
               r.Code AS RoleCode, r.Name AS RoleName
        FROM security.UserCompany uc
        INNER JOIN security.user u ON u.Id = uc.UserId
        LEFT JOIN security.Role r ON r.Id = uc.RoleId
        WHERE uc.CompanyId = @CompanyId AND uc.IsDeleted = FALSE AND uc.IsActive = TRUE";

    public const string Create = @"
        INSERT INTO security.UserCompany
            (UserId, CompanyId, RoleId, AccessLevel, IsActive, UserRegistration)
        VALUES
            (@UserId, @CompanyId, @RoleId, @AccessLevel, @IsActive, @UserRegistration)";

    public const string UpdateAccessLevel = @"
        UPDATE security.UserCompany
        SET AccessLevel = @AccessLevel, UserUpdate = @UserUpdate, DateUpdate = NOW()
        WHERE UserId = @UserId AND CompanyId = @CompanyId AND IsDeleted = FALSE";

    public const string UpdateRole = @"
        UPDATE security.UserCompany
        SET RoleId = @RoleId, UserUpdate = @UserUpdate, DateUpdate = NOW()
        WHERE UserId = @UserId AND CompanyId = @CompanyId AND IsDeleted = FALSE";

    public const string SoftDelete = @"
        UPDATE security.UserCompany
        SET IsDeleted = TRUE, IsActive = FALSE,
            DateDeleted = NOW(), UserDeleted = @UserDeleted
        WHERE UserId = @UserId AND CompanyId = @CompanyId AND IsDeleted = FALSE";

    public const string Exists = @"
        SELECT COUNT(1)
        FROM security.UserCompany
        WHERE UserId = @UserId AND CompanyId = @CompanyId AND IsDeleted = FALSE";

    public const string GetPagedByCompanyId = @"
        SELECT uc.UserId, uc.CompanyId, uc.AccessLevel, uc.IsActive,
               u.Email, u.FirstName, u.LastName
        FROM security.UserCompany uc
        INNER JOIN security.user u ON u.Id = uc.UserId
        WHERE uc.CompanyId = @CompanyId AND uc.IsDeleted = FALSE
        ORDER BY u.Email
        LIMIT @PageSize OFFSET @Offset";

    public const string CountPagedByCompanyId = @"
        SELECT COUNT(*)
        FROM security.UserCompany uc
        WHERE uc.CompanyId = @CompanyId AND uc.IsDeleted = FALSE";

    public const string HasCompanyAccess = @"
        SELECT COUNT(1)
        FROM security.UserCompany uc
        WHERE uc.UserId = @UserId AND uc.CompanyId = @CompanyId
          AND uc.IsActive = TRUE AND uc.IsDeleted = FALSE";
}
