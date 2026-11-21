using System.Text.RegularExpressions;
using Auth0rize.Domain.Exceptions;

namespace Auth0rize.Application.Services;

/// <summary>
/// Reglas del logo que cada dominio muestra en todas sus plantillas SSO.
/// Admite una URL http(s) o una imagen embebida como data URL (base64).
/// </summary>
public static class DomainLogoRules
{
    public const int MaxLength = 800_000;

    private static readonly Regex DataUrlPattern = new(
        @"^data:image/(?:png|jpe?g|gif|webp|svg\+xml);base64,[A-Za-z0-9+/=\s]+$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static string Normalize(string? logoUrl)
    {
        var value = (logoUrl ?? string.Empty).Trim();
        if (value.Length == 0)
        {
            return string.Empty;
        }

        if (value.Length > MaxLength)
        {
            throw new ValidationException(
                "LogoUrl",
                $"El logo supera el tamaño máximo permitido ({MaxLength} caracteres). Usa una imagen más ligera");
        }

        if (value.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
        {
            if (!DataUrlPattern.IsMatch(value))
            {
                throw new ValidationException(
                    "LogoUrl",
                    "El logo embebido debe ser una imagen base64 (png, jpg, gif, webp o svg)");
            }

            return value;
        }

        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new ValidationException(
                "LogoUrl",
                "El logo debe ser una URL http(s) o una imagen embebida en base64");
        }

        return value;
    }
}
