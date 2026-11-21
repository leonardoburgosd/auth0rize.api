namespace Auth0rize.Infrastructure.Data.Queries;

public static class SsoPageQueries
{
    public const string GetById = @"
        SELECT sp.Id AS ""Id"", sp.DomainId AS ""DomainId"", sp.Code AS ""Code"", sp.Name AS ""Name"",
               sp.PageType AS ""PageType"", sp.IsActive AS ""IsActive"",
               sp.RegistrationDate AS ""RegistrationDate"", sp.IsDeleted AS ""IsDeleted"",
               d.Name AS ""DomainName"", d.LogoUrl AS ""DomainLogoUrl""
        FROM security.SsoPage sp
        LEFT JOIN security.Domain d ON d.Id = sp.DomainId
        WHERE sp.Id = @Id AND sp.IsDeleted = FALSE";

    public const string GetByDomainIdAndCode = @"
        SELECT sp.Id AS ""Id"", sp.DomainId AS ""DomainId"", sp.Code AS ""Code"", sp.Name AS ""Name"",
               sp.PageType AS ""PageType"", sp.IsActive AS ""IsActive"",
               sp.RegistrationDate AS ""RegistrationDate""
        FROM security.SsoPage sp
        WHERE sp.DomainId = @DomainId AND sp.Code = @Code AND sp.IsDeleted = FALSE";

    public const string GetByDomainId = @"
        SELECT sp.Id AS ""Id"", sp.DomainId AS ""DomainId"", sp.Code AS ""Code"", sp.Name AS ""Name"",
               sp.PageType AS ""PageType"", sp.IsActive AS ""IsActive"",
               sp.RegistrationDate AS ""RegistrationDate""
        FROM security.SsoPage sp
        WHERE sp.DomainId = @DomainId AND sp.IsDeleted = FALSE
        ORDER BY sp.PageType, sp.Name";

    public const string GetAll = @"
        SELECT sp.Id AS ""Id"", sp.DomainId AS ""DomainId"", sp.Code AS ""Code"", sp.Name AS ""Name"",
               sp.PageType AS ""PageType"", sp.IsActive AS ""IsActive"",
               sp.RegistrationDate AS ""RegistrationDate""
        FROM security.SsoPage sp
        WHERE sp.IsDeleted = FALSE
        ORDER BY sp.DomainId, sp.PageType";

    public const string Create = @"
        INSERT INTO security.SsoPage
            (DomainId, Code, Name, PageType, IsActive, UserRegistration)
        VALUES
            (@DomainId, @Code, @Name, @PageType, @IsActive, @UserRegistration)
        RETURNING Id";

    public const string Update = @"
        UPDATE security.SsoPage
        SET Name = @Name, IsActive = @IsActive,
            UserUpdate = @UserUpdate, DateUpdate = NOW()
        WHERE Id = @Id AND IsDeleted = FALSE";

    public const string SoftDelete = @"
        UPDATE security.SsoPage
        SET IsDeleted = TRUE, IsActive = FALSE,
            UserUpdate = @UserUpdate, DateUpdate = NOW()
        WHERE Id = @Id AND IsDeleted = FALSE";

    public const string CodeExistsInDomain = @"
        SELECT COUNT(1)
        FROM security.SsoPage
        WHERE DomainId = @DomainId AND Code = @Code AND IsDeleted = FALSE
          AND (@ExcludeId IS NULL OR Id <> @ExcludeId)";

    public const string GetActiveByDomainAndType = @"
        SELECT sp.Id AS ""Id"", sp.DomainId AS ""DomainId"", sp.Code AS ""Code"", sp.Name AS ""Name"",
               sp.PageType AS ""PageType"", sp.IsActive AS ""IsActive""
        FROM security.SsoPage sp
        WHERE sp.DomainId = @DomainId AND sp.PageType = @PageType
          AND sp.IsActive = TRUE AND sp.IsDeleted = FALSE
        LIMIT 1";

    public const string CreateDefaultForDomain = @"
        INSERT INTO security.SsoPage (DomainId, Code, Name, PageType, IsActive, UserRegistration)
        VALUES
            (@DomainId, 'login', 'Login', 'LOGIN', TRUE, @UserRegistration),
            (@DomainId, 'forgot-password', 'Forgot Password', 'FORGOT_PASSWORD', TRUE, @UserRegistration),
            (@DomainId, 'reset-password', 'Reset Password', 'RESET_PASSWORD', TRUE, @UserRegistration),
            (@DomainId, 'mfa', 'MFA Challenge', 'MFA', TRUE, @UserRegistration),
            (@DomainId, 'confirm-account', 'Account Confirmation', 'ACCOUNT_CONFIRMATION', TRUE, @UserRegistration)
        ON CONFLICT (DomainId, Code) DO NOTHING";
}
