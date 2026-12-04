using Auth0rize.Application.DTOs.Responses;
using Auth0rize.Application.Interfaces;
using Auth0rize.Infrastructure.Data;
using Auth0rize.Infrastructure.Data.Queries;
using Dapper;

namespace Auth0rize.Application.Services;

public sealed class PublicSsoService : IPublicSsoService
{
    private readonly IPostgresConnectionFactory _db;

    public PublicSsoService(IPostgresConnectionFactory db) { _db = db; }

    public async Task<PublicSsoConfigResponse> GetConfigAsync(
        string? clientId,
        long? domainId,
        string? domain,
        CancellationToken ct = default)
    {
        using var c = _db.CreateConnection();

        dynamic application = null;
        if (!string.IsNullOrWhiteSpace(clientId))
        {
            application = await c.QuerySingleOrDefaultAsync(
                PublicSsoQueries.GetApplicationByClientId,
                new { ClientId = clientId.Trim() });
        }

        long? resolvedDomainId = domainId;
        if (resolvedDomainId is null && string.IsNullOrWhiteSpace(domain) && application is not null)
        {
            resolvedDomainId = (long?)application.DomainId;
        }

        dynamic domainRow = null;
        if (resolvedDomainId is not null || !string.IsNullOrWhiteSpace(domain))
        {
            domainRow = await c.QuerySingleOrDefaultAsync(PublicSsoQueries.ResolveDomain, new
            {
                DomainId = resolvedDomainId,
                Domain = string.IsNullOrWhiteSpace(domain) ? null : domain!.Trim()
            });
        }

        var applicationId = application is null ? (long?)null : (long?)application.ApplicationId;
        var applicationName = application is null ? string.Empty : (string?)application.ApplicationName ?? string.Empty;
        var resolvedClientId = application is null ? (clientId ?? string.Empty) : (string?)application.ClientId ?? string.Empty;
        var domainKey = domainRow is null ? (long?)null : (long?)domainRow.Id;
        var domainName = domainRow is null ? string.Empty : (string?)domainRow.Name ?? string.Empty;
        var logoUrl = domainRow is null ? null : (string?)domainRow.LogoUrl;

        var pages = new List<PublicSsoPageResponse>();
        if (domainKey is not null)
        {
            var rows = await c.QueryAsync(PublicSsoQueries.GetDefaultTemplatesByDomain, new { DomainId = domainKey });
            foreach (var row in rows)
            {
                pages.Add(new PublicSsoPageResponse
                {
                    PageType = (string?)row.PageType ?? string.Empty,
                    Code = (string?)row.Code ?? string.Empty,
                    Name = (string?)row.PageName ?? string.Empty,
                    TemplateId = (long?)row.TemplateId ?? 0,
                    TemplateName = (string?)row.TemplateName ?? string.Empty,
                    Version = (int?)row.Version ?? 0,
                    Html = ApplyBranding((string?)row.HtmlTemplate, logoUrl, domainName, applicationName)
                });
            }
        }

        return new PublicSsoConfigResponse
        {
            ApplicationId = applicationId,
            ClientId = resolvedClientId,
            ApplicationName = applicationName,
            DomainId = domainKey,
            DomainName = domainName,
            LogoUrl = logoUrl,
            Pages = pages
        };
    }

    /// <summary>
    /// Sustituye los marcadores que el editor de plantillas inserta para la marca
    /// del dominio (ver dashboard: SSO → plantillas).
    /// </summary>
    private static string ApplyBranding(string? html, string? logoUrl, string? domainName, string? applicationName)
    {
        if (string.IsNullOrWhiteSpace(html)) return string.Empty;

        return html
            .Replace("{{logoUrl}}", logoUrl ?? string.Empty)
            .Replace("{{domainName}}", domainName ?? string.Empty)
            .Replace("{{applicationName}}", applicationName ?? string.Empty);
    }
}
