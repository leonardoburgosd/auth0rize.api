namespace Auth0rize.Infrastructure.Data.Queries;

public static class CompanyQueries
{
    public const string GetById = """
        SELECT c.Id, c.Code, c.DomainId, c.Name, c.Description,
               c.IsActive, c.IsDeleted, c.RegistrationDate
        FROM organization.Company c
        WHERE c.Id = @Id AND c.IsDeleted = FALSE
        """;

    public const string GetByCode = """
        SELECT c.Id, c.Code, c.DomainId, c.Name, c.Description,
               c.IsActive, c.IsDeleted, c.RegistrationDate
        FROM organization.Company c
        WHERE c.Code = @Code AND c.IsDeleted = FALSE
        """;

    public const string GetByDomainId = """
        SELECT c.Id, c.Code, c.DomainId, c.Name, c.Description,
               c.IsActive, c.RegistrationDate
        FROM organization.Company c
        WHERE c.DomainId = @DomainId AND c.IsDeleted = FALSE
        ORDER BY c.Name
        """;

    public const string GetPaged = """
        SELECT c.Id, c.Code, c.DomainId, c.Name, c.Description,
               c.IsActive, c.RegistrationDate
        FROM organization.Company c
        WHERE c.IsDeleted = FALSE
          AND (@DomainId IS NULL OR c.DomainId = @DomainId)
          AND (@Search IS NULL
               OR LOWER(c.Name) LIKE LOWER(@SearchPattern)
               OR LOWER(c.Description) LIKE LOWER(@SearchPattern))
        ORDER BY c.RegistrationDate DESC
        LIMIT @PageSize OFFSET @Offset
        """;

    public const string CountPaged = """
        SELECT COUNT(*)
        FROM organization.Company c
        WHERE c.IsDeleted = FALSE
          AND (@DomainId IS NULL OR c.DomainId = @DomainId)
          AND (@Search IS NULL
               OR LOWER(c.Name) LIKE LOWER(@SearchPattern)
               OR LOWER(c.Description) LIKE LOWER(@SearchPattern))
        """;

    public const string Create = """
        INSERT INTO organization.Company
            (DomainId, Name, Description, IsActive, UserRegistration)
        VALUES
            (@DomainId, @Name, @Description, @IsActive, @UserRegistration)
        RETURNING Id
        """;

    public const string Update = """
        UPDATE organization.Company
        SET Name = @Name,
            Description = @Description,
            IsActive = @IsActive,
            UserUpdate = @UserUpdate,
            DateUpdate = NOW()
        WHERE Id = @Id AND IsDeleted = FALSE
        """;

    public const string SoftDelete = """
        UPDATE organization.Company
        SET IsDeleted = TRUE,
            IsActive = FALSE,
            DateDeleted = NOW(),
            UserDeleted = @UserDeleted
        WHERE Id = @Id AND IsDeleted = FALSE
        """;

    public const string NameExistsInDomain = """
        SELECT COUNT(1)
        FROM organization.Company
        WHERE DomainId = @DomainId AND LOWER(Name) = LOWER(@Name) AND IsDeleted = FALSE
          AND (@ExcludeId IS NULL OR Id <> @ExcludeId)
        """;

    public const string ExistsById = """
        SELECT COUNT(1)
        FROM organization.Company
        WHERE Id = @Id AND IsDeleted = FALSE
        """;
}
