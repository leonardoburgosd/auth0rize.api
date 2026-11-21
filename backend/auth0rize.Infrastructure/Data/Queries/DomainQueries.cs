namespace Auth0rize.Infrastructure.Data.Queries;

public static class DomainQueries
{
    public const string GetById = """
        SELECT d.id AS "Id", d.code AS "Code", d.name AS "Name", d.description AS "Description",
               d.emaildomain AS "EmailDomain", d.logourl AS "LogoUrl", d.isactive AS "IsActive", d.isdeleted AS "IsDeleted",
               d.registrationdate AS "RegistrationDate"
        FROM security.domain d
        WHERE d.id = @Id AND d.isdeleted = FALSE
        """;

    public const string GetByCode = """
        SELECT d.id AS "Id", d.code AS "Code", d.name AS "Name", d.description AS "Description",
               d.emaildomain AS "EmailDomain", d.logourl AS "LogoUrl", d.isactive AS "IsActive", d.isdeleted AS "IsDeleted",
               d.registrationdate AS "RegistrationDate"
        FROM security.domain d
        WHERE d.code = @Code AND d.isdeleted = FALSE
        """;

    public const string GetAll = """
        SELECT d.id AS "Id", d.code AS "Code", d.name AS "Name", d.description AS "Description",
               d.emaildomain AS "EmailDomain", NULL::text AS "LogoUrl", d.isactive AS "IsActive",
               d.registrationdate AS "RegistrationDate"
        FROM security.domain d
        WHERE d.isdeleted = FALSE
        ORDER BY d.name
        """;

    public const string GetPaged = """
        SELECT d.id AS "Id", d.code AS "Code", d.name AS "Name", d.description AS "Description",
               d.emaildomain AS "EmailDomain", d.logourl AS "LogoUrl", d.isactive AS "IsActive",
               d.registrationdate AS "RegistrationDate"
        FROM security.domain d
        WHERE d.isdeleted = FALSE
          AND (LOWER(d.name) LIKE LOWER(@SearchPattern)
               OR LOWER(d.emaildomain) LIKE LOWER(@SearchPattern))
        ORDER BY d.registrationdate DESC
        LIMIT @PageSize OFFSET @Offset
        """;

    public const string CountPaged = """
        SELECT COUNT(*)
        FROM security.domain d
        WHERE d.isdeleted = FALSE
          AND (LOWER(d.name) LIKE LOWER(@SearchPattern)
               OR LOWER(d.emaildomain) LIKE LOWER(@SearchPattern))
        """;

    public const string GetPagedNoSearch = """
        SELECT d.id AS "Id", d.code AS "Code", d.name AS "Name", d.description AS "Description",
               d.emaildomain AS "EmailDomain", d.logourl AS "LogoUrl", d.isactive AS "IsActive",
               d.registrationdate AS "RegistrationDate"
        FROM security.domain d
        WHERE d.isdeleted = FALSE
        ORDER BY d.registrationdate DESC
        LIMIT @PageSize OFFSET @Offset
        """;

    public const string CountPagedNoSearch = """
        SELECT COUNT(*)
        FROM security.domain d
        WHERE d.isdeleted = FALSE
        """;

    public const string Create = """
        INSERT INTO security.Domain
            (Name, Description, EmailDomain, LogoUrl, IsActive, UserRegistration)
        VALUES
            (@Name, @Description, @EmailDomain, @LogoUrl, @IsActive, @UserRegistration)
        RETURNING Id
        """;

    public const string Update = """
        UPDATE security.Domain
        SET Name = @Name,
            Description = @Description,
            EmailDomain = @EmailDomain,
            LogoUrl = @LogoUrl,
            IsActive = @IsActive,
            UserUpdate = @UserUpdate,
            DateUpdate = NOW()
        WHERE Id = @Id AND IsDeleted = FALSE
        """;

    public const string SoftDelete = """
        UPDATE security.Domain
        SET IsDeleted = TRUE,
            IsActive = FALSE,
            DateDeleted = NOW(),
            UserDeleted = @UserDeleted
        WHERE Id = @Id AND IsDeleted = FALSE
        """;

    public const string NameExists = """
        SELECT COUNT(1)
        FROM security.Domain
        WHERE LOWER(Name) = LOWER(@Name) AND IsDeleted = FALSE AND (@ExcludeId IS NULL OR Id <> @ExcludeId)
        """;

    public const string EmailDomainExists = """
        SELECT COUNT(1)
        FROM security.Domain
        WHERE LOWER(EmailDomain) = LOWER(@EmailDomain) AND IsDeleted = FALSE AND (@ExcludeId IS NULL OR Id <> @ExcludeId)
        """;

    public const string ExistsById = """
        SELECT COUNT(1)
        FROM security.Domain
        WHERE Id = @Id AND IsDeleted = FALSE
        """;

    public const string GetByEmailDomain = """
        SELECT d.id AS "Id", d.code AS "Code", d.name AS "Name", d.description AS "Description",
               d.emaildomain AS "EmailDomain", d.logourl AS "LogoUrl", d.isactive AS "IsActive",
               d.registrationdate AS "RegistrationDate"
        FROM security.domain d
        WHERE LOWER(d.emaildomain) = LOWER(@EmailDomain)
          AND d.isdeleted = FALSE AND d.isactive = TRUE
        """;
}
