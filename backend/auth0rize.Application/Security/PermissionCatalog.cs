namespace Auth0rize.Application.Security;

/// <summary>
/// Traduce los códigos de permiso almacenados en base de datos (UPPER_SNAKE)
/// a los códigos de política usados por los controladores (dotted.lowercase).
/// Mantener el mapeo en un único lugar evita que un rol reciba permisos que
/// ninguna política reconoce.
/// </summary>
public static class PermissionCatalog
{
    private static readonly Dictionary<string, string> PolicyCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["USER_READ"] = "users.read",
        ["USER_CREATE"] = "users.create",
        ["USER_UPDATE"] = "users.update",
        ["USER_DELETE"] = "users.delete",

        ["DOMAIN_READ"] = "domains.read",
        ["DOMAIN_CREATE"] = "domains.create",
        ["DOMAIN_UPDATE"] = "domains.update",
        ["DOMAIN_DELETE"] = "domains.delete",

        ["COMPANY_READ"] = "companies.read",
        ["COMPANY_CREATE"] = "companies.create",
        ["COMPANY_UPDATE"] = "companies.update",
        ["COMPANY_DELETE"] = "companies.delete",

        ["APPLICATION_READ"] = "applications.read",
        ["APPLICATION_CREATE"] = "applications.create",
        ["APPLICATION_UPDATE"] = "applications.update",
        ["APPLICATION_DELETE"] = "applications.delete",

        ["SSO_READ"] = "sso.read",
        ["SSO_UPDATE"] = "sso.update",

        ["APPLICATION_ACCESS_READ"] = "applications.read",
        ["APPLICATION_ACCESS_GRANT"] = "users.update",
        ["APPLICATION_ACCESS_REVOKE"] = "users.update",

        ["ROLE_READ"] = "roles.read",
        ["ROLE_ASSIGN"] = "roles.update",

        ["AUDIT_READ"] = "audit.read",

        ["ADMIN_PANEL_ACCESS"] = "admin.panel"
    };

    public static string? ToPolicyCode(string? databaseCode)
    {
        if (string.IsNullOrWhiteSpace(databaseCode))
            return null;

        var code = databaseCode.Trim();
        if (PolicyCodes.TryGetValue(code, out var policy))
            return policy;

        // Los permisos que ya vienen en formato de política se respetan.
        return code.Contains('.')
            ? code.ToLowerInvariant()
            : null;
    }

    public static bool IsPanelPermission(string? databaseCode) =>
        string.Equals(databaseCode, "ADMIN_PANEL_ACCESS", StringComparison.OrdinalIgnoreCase);
}
