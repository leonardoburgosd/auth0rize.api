namespace Auth0rize.Infrastructure.Data.Queries;

public static class RoleQueries
{
    public const string GetById = """
        SELECT r.Id, r.Code, r.Name, r.Scope, r.Description,
               r.IsSystemRole, r.IsActive
        FROM security.Role r
        WHERE r.Id = @Id AND r.IsActive = TRUE
        """;

    public const string GetByCode = """
        SELECT r.Id, r.Code, r.Name, r.Scope, r.Description,
               r.IsSystemRole, r.IsActive
        FROM security.Role r
        WHERE r.Code = @Code AND r.IsActive = TRUE
        """;

    public const string GetAll = """
        SELECT r.Id, r.Code, r.Name, r.Scope, r.Description,
               r.IsSystemRole, r.IsActive
        FROM security.Role r
        WHERE r.IsActive = TRUE
        ORDER BY r.Name
        """;

    public const string GetByScope = """
        SELECT r.Id, r.Code, r.Name, r.Scope, r.Description,
               r.IsSystemRole, r.IsActive
        FROM security.Role r
        WHERE r.Scope = @Scope AND r.IsActive = TRUE
        ORDER BY r.Name
        """;

    public const string GetPermissionsByRoleId = """
        SELECT p.Id, p.Code, p.Name, p.Resource, p.Action
        FROM security.Permission p
        INNER JOIN security.RolePermission rp ON rp.PermissionId = p.Id
        WHERE rp.RoleId = @RoleId AND p.IsActive = TRUE
        """;

    public const string GetPaged = """
        SELECT r.Id, r.Code, r.Name, r.Scope, r.Description,
               r.IsSystemRole, r.IsActive
        FROM security.Role r
        WHERE r.IsActive = TRUE
          AND (@Search IS NULL OR LOWER(r.Name) LIKE LOWER(@SearchPattern))
        ORDER BY r.Name
        LIMIT @PageSize OFFSET @Offset
        """;

    public const string CountPaged = """
        SELECT COUNT(*)
        FROM security.Role r
        WHERE r.IsActive = TRUE
          AND (@Search IS NULL OR LOWER(r.Name) LIKE LOWER(@SearchPattern))
        """;
}
