namespace Auth0rize.Infrastructure.Data.Queries;

public static class SsoTemplateQueries
{
    public const string GetById = @"
        SELECT st.Id AS ""Id"", st.SsoPageId AS ""SsoPageId"", st.ParentTemplateId AS ""ParentTemplateId"",
               st.Name AS ""Name"", st.Version AS ""Version"",
               st.HtmlTemplate AS ""HtmlTemplate"", st.CssTemplate AS ""CssTemplate"",
               st.IsDefault AS ""IsDefault"", st.IsActive AS ""IsActive"",
               st.RegistrationDate AS ""RegistrationDate"", st.IsDeleted AS ""IsDeleted""
        FROM security.SsoTemplate st
        WHERE st.Id = @Id AND st.IsDeleted = FALSE";

    public const string GetActiveByPageId = @"
        SELECT st.Id AS ""Id"", st.SsoPageId AS ""SsoPageId"", st.ParentTemplateId AS ""ParentTemplateId"",
               st.Name AS ""Name"", st.Version AS ""Version"",
               st.HtmlTemplate AS ""HtmlTemplate"", st.CssTemplate AS ""CssTemplate"",
               st.IsDefault AS ""IsDefault"", st.IsActive AS ""IsActive"",
               st.RegistrationDate AS ""RegistrationDate""
        FROM security.SsoTemplate st
        WHERE st.SsoPageId = @SsoPageId AND st.IsActive = TRUE AND st.IsDeleted = FALSE
        LIMIT 1";

    public const string GetDefaultByPageId = @"
        SELECT st.Id AS ""Id"", st.SsoPageId AS ""SsoPageId"", st.ParentTemplateId AS ""ParentTemplateId"",
               st.Name AS ""Name"", st.Version AS ""Version"",
               st.HtmlTemplate AS ""HtmlTemplate"", st.CssTemplate AS ""CssTemplate"",
               st.IsDefault AS ""IsDefault"", st.IsActive AS ""IsActive"",
               st.RegistrationDate AS ""RegistrationDate""
        FROM security.SsoTemplate st
        WHERE st.SsoPageId = @SsoPageId AND st.IsDefault = TRUE AND st.IsDeleted = FALSE
        LIMIT 1";

    public const string GetByPageId = @"
        SELECT st.Id AS ""Id"", st.SsoPageId AS ""SsoPageId"", st.ParentTemplateId AS ""ParentTemplateId"",
               st.Name AS ""Name"", st.Version AS ""Version"",
               st.HtmlTemplate AS ""HtmlTemplate"", st.CssTemplate AS ""CssTemplate"",
               st.IsDefault AS ""IsDefault"", st.IsActive AS ""IsActive"",
               st.RegistrationDate AS ""RegistrationDate""
        FROM security.SsoTemplate st
        WHERE st.SsoPageId = @SsoPageId AND st.IsDeleted = FALSE
        ORDER BY st.Version DESC";

    public const string Create = @"
        INSERT INTO security.SsoTemplate
            (SsoPageId, ParentTemplateId, Name, Version, HtmlTemplate, CssTemplate,
             IsDefault, IsActive, UserRegistration)
        VALUES
            (@SsoPageId, @ParentTemplateId, @Name, @Version, @HtmlTemplate, @CssTemplate,
             @IsDefault, @IsActive, @UserRegistration)
        RETURNING Id";

    public const string Update = @"
        UPDATE security.SsoTemplate
        SET Name = @Name, HtmlTemplate = @HtmlTemplate, CssTemplate = @CssTemplate,
            IsDefault = @IsDefault, IsActive = @IsActive,
            UserUpdate = @UserUpdate, DateUpdate = NOW()
        WHERE Id = @Id AND IsDeleted = FALSE";

    public const string ClearDefaultByPageId = @"
        UPDATE security.SsoTemplate
        SET IsDefault = FALSE, UserUpdate = @UserUpdate, DateUpdate = NOW()
        WHERE SsoPageId = @SsoPageId AND IsDefault = TRUE AND IsDeleted = FALSE";

    public const string SetActive = @"
        UPDATE security.SsoTemplate
        SET IsActive = FALSE
        WHERE SsoPageId = @SsoPageId AND IsActive = TRUE AND IsDeleted = FALSE";

    public const string SoftDelete = @"
        UPDATE security.SsoTemplate
        SET IsDeleted = TRUE, IsActive = FALSE,
            UserUpdate = @UserUpdate, DateUpdate = NOW()
        WHERE Id = @Id AND IsDeleted = FALSE";

    public const string GetLatestVersionByPageId = @"
        SELECT COALESCE(MAX(st.Version), 0)
        FROM security.SsoTemplate st
        WHERE st.SsoPageId = @SsoPageId";

    public const string VersionExistsInPage = @"
        SELECT COUNT(1)
        FROM security.SsoTemplate
        WHERE SsoPageId = @SsoPageId AND Version = @Version AND IsDeleted = FALSE
          AND (@ExcludeId IS NULL OR Id <> @ExcludeId)";

    public const string CloneDefaultForDomain = @"
        INSERT INTO security.SsoTemplate
            (SsoPageId, ParentTemplateId, Name, Version, HtmlTemplate, CssTemplate,
             IsDefault, IsActive, UserRegistration)
        SELECT tgt.Id, NULL, src.Name, 1, src.HtmlTemplate, '',
               TRUE, TRUE, @UserRegistration
        FROM security.SsoPage tgt
        INNER JOIN (
            SELECT sp.PageType, st.Name, st.HtmlTemplate,
                   ROW_NUMBER() OVER (PARTITION BY sp.PageType ORDER BY st.Id ASC) AS rn
            FROM security.SsoTemplate st
            INNER JOIN security.SsoPage sp ON sp.Id = st.SsoPageId
            WHERE st.IsDefault = TRUE AND st.IsDeleted = FALSE AND sp.IsDeleted = FALSE
        ) src ON src.PageType = tgt.PageType AND src.rn = 1
        WHERE tgt.DomainId = @DomainId AND tgt.IsDeleted = FALSE
          AND NOT EXISTS (
              SELECT 1 FROM security.SsoTemplate existing
              WHERE existing.SsoPageId = tgt.Id
                AND existing.IsDefault = TRUE AND existing.IsDeleted = FALSE
          )";
}
