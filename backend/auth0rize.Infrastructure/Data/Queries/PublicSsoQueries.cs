namespace Auth0rize.Infrastructure.Data.Queries;

/// <summary>
/// Consultas de solo lectura que usa el portal de autenticación antes de que haya
/// una sesión: resuelven el dominio del cliente y el diseño predeterminado de cada
/// vista del SSO.
/// </summary>
public static class PublicSsoQueries
{
    public const string GetApplicationByClientId = @"
        SELECT a.Id AS ""ApplicationId"", a.Name AS ""ApplicationName"", a.ClientId AS ""ClientId"",
               d.Id AS ""DomainId"", d.Name AS ""DomainName"", d.LogoUrl AS ""LogoUrl""
        FROM application.Application a
        LEFT JOIN application.ApplicationDomain ad
               ON ad.ApplicationId = a.Id AND ad.IsActive = TRUE
        LEFT JOIN security.Domain d
               ON d.Id = ad.DomainId AND d.IsDeleted = FALSE AND d.IsActive = TRUE
        WHERE a.ClientId = @ClientId AND a.IsActive = TRUE AND a.IsDeleted = FALSE
        ORDER BY ad.RegistrationDate NULLS LAST
        LIMIT 1";

    public const string ResolveDomain = @"
        SELECT d.Id AS ""Id"", d.Name AS ""Name"", d.LogoUrl AS ""LogoUrl""
        FROM security.Domain d
        WHERE d.IsDeleted = FALSE AND d.IsActive = TRUE
          AND (@DomainId IS NULL OR d.Id = @DomainId)
          AND (@Domain IS NULL OR d.Code::text = @Domain OR LOWER(d.Name) = LOWER(@Domain))
        ORDER BY d.Id
        LIMIT 1";

    public const string GetDefaultTemplatesByDomain = @"
        SELECT sp.PageType AS ""PageType"", sp.Code AS ""Code"", sp.Name AS ""PageName"",
               st.Id AS ""TemplateId"", st.Name AS ""TemplateName"",
               st.Version AS ""Version"", st.HtmlTemplate AS ""HtmlTemplate""
        FROM security.SsoPage sp
        INNER JOIN security.SsoTemplate st
                ON st.SsoPageId = sp.Id AND st.IsDefault = TRUE AND st.IsDeleted = FALSE
        WHERE sp.DomainId = @DomainId AND sp.IsActive = TRUE AND sp.IsDeleted = FALSE
        ORDER BY sp.PageType";
}
