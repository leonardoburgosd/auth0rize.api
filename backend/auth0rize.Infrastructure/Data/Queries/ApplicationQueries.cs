namespace Auth0rize.Infrastructure.Data.Queries;

public static class ApplicationQueries
{
    public const string GetById = """
        SELECT a.Id, a.Code, a.Name, a.Description, a.ClientId,
               a.IsConfidential, a.IsActive, a.IsDeleted, a.RegistrationDate
        FROM application.Application a
        WHERE a.Id = @Id AND a.IsDeleted = FALSE
        """;

    public const string GetByCode = """
        SELECT a.Id, a.Code, a.Name, a.Description, a.ClientId,
               a.IsConfidential, a.IsActive, a.IsDeleted, a.RegistrationDate
        FROM application.Application a
        WHERE a.Code = @Code AND a.IsDeleted = FALSE
        """;

    public const string GetByClientId = """
        SELECT a.Id, a.Code, a.Name, a.Description, a.ClientId,
               a.ClientSecretHash, a.IsConfidential, a.IsActive,
               a.IsDeleted, a.RegistrationDate
        FROM application.Application a
        WHERE a.ClientId = @ClientId AND a.IsDeleted = FALSE
        """;

    public const string GetAll = """
        SELECT a.Id, a.Code, a.Name, a.Description, a.ClientId,
               a.IsConfidential, a.IsActive, a.RegistrationDate
        FROM application.Application a
        WHERE a.IsDeleted = FALSE
        ORDER BY a.Name
        """;

    public const string GetPaged = """
        SELECT a.Id, a.Code, a.Name, a.Description, a.ClientId,
               a.IsConfidential, a.IsActive, a.RegistrationDate
        FROM application.Application a
        WHERE a.IsDeleted = FALSE
          AND (@Search IS NULL
               OR LOWER(a.Name) LIKE LOWER(@SearchPattern)
               OR LOWER(a.ClientId) LIKE LOWER(@SearchPattern))
        ORDER BY a.RegistrationDate DESC
        LIMIT @PageSize OFFSET @Offset
        """;

    public const string CountPaged = """
        SELECT COUNT(*)
        FROM application.Application a
        WHERE a.IsDeleted = FALSE
          AND (@Search IS NULL
               OR LOWER(a.Name) LIKE LOWER(@SearchPattern)
               OR LOWER(a.ClientId) LIKE LOWER(@SearchPattern))
        """;

    public const string Create = """
        INSERT INTO application.Application
            (Name, Description, ClientId, ClientSecretHash, IsConfidential, IsActive, UserRegistration)
        VALUES
            (@Name, @Description, @ClientId, @ClientSecretHash, @IsConfidential, @IsActive, @UserRegistration)
        RETURNING Id
        """;

    public const string Update = """
        UPDATE application.Application
        SET Name = @Name,
            Description = @Description,
            ClientSecretHash = @ClientSecretHash,
            IsConfidential = @IsConfidential,
            IsActive = @IsActive,
            UserUpdate = @UserUpdate,
            DateUpdate = NOW()
        WHERE Id = @Id AND IsDeleted = FALSE
        """;

    public const string SoftDelete = """
        UPDATE application.Application
        SET IsDeleted = TRUE,
            IsActive = FALSE,
            DateDeleted = NOW(),
            UserDeleted = @UserDeleted
        WHERE Id = @Id AND IsDeleted = FALSE
        """;

    public const string ClientIdExists = """
        SELECT COUNT(1)
        FROM application.Application
        WHERE ClientId = @ClientId AND IsDeleted = FALSE
          AND (@ExcludeId IS NULL OR Id <> @ExcludeId)
        """;

    public const string NameExists = """
        SELECT COUNT(1)
        FROM application.Application
        WHERE LOWER(Name) = LOWER(@Name) AND IsDeleted = FALSE
          AND (@ExcludeId IS NULL OR Id <> @ExcludeId)
        """;

    public const string GetRedirectUris = """
        SELECT aru.Id, aru.ApplicationId, aru.RedirectUri, aru.IsActive
        FROM application.ApplicationRedirectUri aru
        WHERE aru.ApplicationId = @ApplicationId AND aru.IsActive = TRUE
        """;

    public const string GetRedirectUriValues = """
        SELECT aru.RedirectUri
        FROM application.ApplicationRedirectUri aru
        WHERE aru.ApplicationId = @ApplicationId AND aru.IsActive = TRUE
        """;

    public const string ExistsById = """
        SELECT COUNT(1)
        FROM application.Application
        WHERE Id = @Id AND IsDeleted = FALSE
        """;

    public const string GetScopesByApplicationId = """
        SELECT s.Id, s.Code, s.Name, s.Description
        FROM application.Scope s
        INNER JOIN application.ApplicationScope aus ON aus.ScopeId = s.Id
        WHERE aus.ApplicationId = @ApplicationId AND s.IsActive = TRUE
        """;

    public const string GetDomainsByApplicationId = """
        SELECT d.Id, d.Code, d.Name, d.EmailDomain
        FROM security.Domain d
        INNER JOIN application.ApplicationDomain ad ON ad.DomainId = d.Id
        WHERE ad.ApplicationId = @ApplicationId AND ad.IsActive = TRUE AND d.IsDeleted = FALSE
        """;

    public const string GetCompaniesByApplicationId = """
        SELECT c.Id, c.Code, c.Name, c.DomainId
        FROM organization.Company c
        INNER JOIN application.ApplicationCompany ac ON ac.CompanyId = c.Id
        WHERE ac.ApplicationId = @ApplicationId AND ac.IsActive = TRUE AND c.IsDeleted = FALSE
        """;
}
