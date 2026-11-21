using System.Text.RegularExpressions;
using Auth0rize.Domain.Exceptions;

namespace Auth0rize.Application.Services;

public static partial class SsoTemplateRules
{
    public sealed record FieldRequirement(string Key, string Label, string[] Aliases);

    private static readonly IReadOnlyDictionary<string, FieldRequirement[]> RequiredFields =
        new Dictionary<string, FieldRequirement[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["LOGIN"] =
            [
                new("username", "Nombre de usuario o correo", ["username", "email", "user", "identifier"])
            ],
            ["FORGOT_PASSWORD"] =
            [
                new("email", "Correo electrónico", ["email", "username"])
            ],
            ["RESET_PASSWORD"] =
            [
                new("password", "Nueva contraseña", ["password", "newpassword", "password1"]),
                new("confirmPassword", "Confirmar contraseña", ["confirmpassword", "passwordconfirm", "password2", "confirm"])
            ],
            ["MFA"] =
            [
                new("code", "Código de verificación", ["code", "otp", "totp", "token", "mfacode"])
            ],
            ["ACCOUNT_CONFIRMATION"] = []
        };

    public static IReadOnlyList<FieldRequirement> RequirementsFor(string? pageType)
    {
        var key = (pageType ?? "LOGIN").ToUpperInvariant();
        return RequiredFields.TryGetValue(key, out var requirements) ? requirements : [];
    }

    public static IReadOnlyList<FieldRequirement> GetMissingFields(string? pageType, string? html)
    {
        var requirements = RequirementsFor(pageType);
        if (requirements.Count == 0)
        {
            return [];
        }

        var names = ExtractFieldNames(html ?? string.Empty);
        return requirements
            .Where(requirement => !requirement.Aliases.Any(alias => names.Contains(Normalize(alias))))
            .ToList();
    }

    public static void EnsureRequiredFields(string? pageType, string? html)
    {
        var missing = GetMissingFields(pageType, html);
        if (missing.Count == 0)
        {
            return;
        }

        var labels = string.Join(", ", missing.Select(field => $"{field.Label} (name=\"{field.Key}\")"));
        throw new DomainException(
            "SSO_TEMPLATE_REQUIRED_FIELDS",
            $"La plantilla debe conservar los campos básicos de la página: {labels}.");
    }

    public static void EnsureNoCss(string? cssTemplate, string? html)
    {
        if (!string.IsNullOrWhiteSpace(cssTemplate) || (html is not null && CssRegex().IsMatch(html)))
        {
            throw new DomainException(
                "SSO_TEMPLATE_CSS_NOT_ALLOWED",
                "No se permite registrar CSS en las plantillas. Usa únicamente clases de Tailwind en el HTML: elimina bloques <style>, hojas externas y atributos style.");
        }
    }

    private static HashSet<string> ExtractFieldNames(string html)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (Match match in FieldAttributeRegex().Matches(html))
        {
            var value = match.Groups[1].Value;
            if (string.IsNullOrWhiteSpace(value))
            {
                value = match.Groups[2].Value;
            }
            if (string.IsNullOrWhiteSpace(value))
            {
                value = match.Groups[3].Value;
            }

            if (!string.IsNullOrWhiteSpace(value))
            {
                names.Add(Normalize(value));
            }
        }

        return names;
    }

    private static string Normalize(string value) =>
        new string(value.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());

    [GeneratedRegex("""(?:^|[\s"'<])(?:name|id)\s*=\s*(?:"([^"]*)"|'([^']*)'|([^\s"'>`]+))""", RegexOptions.IgnoreCase)]
    private static partial Regex FieldAttributeRegex();

    [GeneratedRegex("""(?:<style[\s>])|(?:<link[^>]*rel\s*=\s*["']?stylesheet)|(?:\sstyle\s*=)""", RegexOptions.IgnoreCase)]
    private static partial Regex CssRegex();
}
