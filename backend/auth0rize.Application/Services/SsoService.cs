using Auth0rize.Application.DTOs.Requests;
using Auth0rize.Application.DTOs.Responses;
using Auth0rize.Application.Interfaces;
using Auth0rize.Application.Mapping;
using Auth0rize.Domain.Exceptions;
using Auth0rize.Infrastructure.Data;
using Microsoft.Extensions.Configuration;
using Auth0rize.Infrastructure.Data.Queries;
using Dapper;

namespace Auth0rize.Application.Services;

public sealed class SsoService : ISsoService
{
    private readonly IPostgresConnectionFactory _db;
    private readonly IConfiguration _configuration;

    public SsoService(IPostgresConnectionFactory db, IConfiguration configuration)
    {
        _db = db;
        _configuration = configuration;
    }

    private bool IsDemoMode() => _configuration.GetValue<bool>("Demo:Enabled");

    public async Task<SsoPageResponse> GetPageByIdAsync(long id, CancellationToken ct = default)
    {
        using var c = _db.CreateConnection();
        var page = await c.QuerySingleOrDefaultAsync(SsoPageQueries.GetById, new { Id = id });
        if (page is null) throw new NotFoundException("SsoPage", id);
        return EntityMapper.MapSsoPageWithBranding(page);
    }

    public async Task<IReadOnlyList<SsoPageResponse>> GetPagesByDomainIdAsync(long domainId, CancellationToken ct = default)
    {
        using var c = _db.CreateConnection();
        var pages = await c.QueryAsync(SsoPageQueries.GetByDomainId, new { DomainId = domainId });
        return pages.Select(p => (SsoPageResponse)EntityMapper.MapSsoPage(p)).ToList();
    }

    public async Task<SsoPageResponse> CreatePageAsync(CreateSsoPageRequest request, long performedByUserId, CancellationToken ct = default)
    {
        using var c = _db.CreateConnection();
        using var t = c.BeginTransaction();
        try
        {
            if (await c.ExecuteScalarAsync<bool>(SsoPageQueries.CodeExistsInDomain, new { request.DomainId, request.Code, ExcludeId = (long?)null }, t))
                throw new ConflictException("SsoPage", $"Code '{request.Code}' already exists in this domain.");

            var id = await c.ExecuteScalarAsync<long>(SsoPageQueries.Create, new
            {
                request.DomainId,
                request.Code,
                request.Name,
                request.PageType,
                request.IsActive,
                UserRegistration = performedByUserId
            }, t);
            t.Commit();

            return await GetPageByIdAsync(id, ct);
        }
        catch
        {
            try { t.Rollback(); } catch { }
            throw;
        }
    }

    public async Task<SsoPageResponse> UpdatePageAsync(long id, UpdateSsoPageRequest request, long performedByUserId, CancellationToken ct = default)
    {
        using var c = _db.CreateConnection();
        using var t = c.BeginTransaction();
        try
        {
            var existing = await c.QuerySingleOrDefaultAsync(SsoPageQueries.GetById, new { Id = id }, t);
            if (existing is null) throw new NotFoundException("SsoPage", id);

            await c.ExecuteAsync(SsoPageQueries.Update, new { Id = id, request.Name, request.IsActive, UserUpdate = performedByUserId }, t);
            t.Commit();

            return await GetPageByIdAsync(id, ct);
        }
        catch
        {
            try { t.Rollback(); } catch { }
            throw;
        }
    }

    public async Task DeletePageAsync(long id, long performedByUserId, CancellationToken ct = default)
    {
        using var c = _db.CreateConnection();
        using var t = c.BeginTransaction();
        try
        {
            var existing = await c.QuerySingleOrDefaultAsync(SsoPageQueries.GetById, new { Id = id }, t);
            if (existing is null) throw new NotFoundException("SsoPage", id);

            await c.ExecuteAsync(SsoPageQueries.SoftDelete, new { Id = id, UserUpdate = performedByUserId }, t);
            t.Commit();
        }
        catch
        {
            try { t.Rollback(); } catch { }
            throw;
        }
    }

    public async Task<SsoPageResponse> GetActivePageByDomainAndTypeAsync(long domainId, string pageType, CancellationToken ct = default)
    {
        using var c = _db.CreateConnection();
        var page = await c.QuerySingleOrDefaultAsync(SsoPageQueries.GetActiveByDomainAndType, new { DomainId = domainId, PageType = pageType });
        if (page is null) throw new NotFoundException("SsoPage", $"Active page for domain {domainId} type {pageType}");
        return EntityMapper.MapSsoPage(page);
    }

    public async Task<SsoTemplateResponse> GetTemplateByIdAsync(long id, CancellationToken ct = default)
    {
        using var c = _db.CreateConnection();
        var template = await c.QuerySingleOrDefaultAsync(SsoTemplateQueries.GetById, new { Id = id });
        if (template is null) throw new NotFoundException("SsoTemplate", id);
        return EntityMapper.MapSsoTemplate(template);
    }

    public async Task<IReadOnlyList<SsoTemplateResponse>> GetTemplatesByPageIdAsync(long ssoPageId, CancellationToken ct = default)
    {
        using var c = _db.CreateConnection();
        var templates = await c.QueryAsync(SsoTemplateQueries.GetByPageId, new { SsoPageId = ssoPageId });
        return templates.Select(t => (SsoTemplateResponse)EntityMapper.MapSsoTemplate(t)).ToList();
    }

    public async Task<SsoTemplateResponse> GetActiveTemplateByPageIdAsync(long ssoPageId, CancellationToken ct = default)
    {
        using var c = _db.CreateConnection();
        var template = await c.QuerySingleOrDefaultAsync(SsoTemplateQueries.GetActiveByPageId, new { SsoPageId = ssoPageId });
        if (template is null) throw new NotFoundException("SsoTemplate", $"Active template for page {ssoPageId}");
        return EntityMapper.MapSsoTemplate(template);
    }

    public async Task<SsoTemplateResponse> GetDefaultTemplateByPageIdAsync(long ssoPageId, CancellationToken ct = default)
    {
        using var c = _db.CreateConnection();
        var template = await c.QuerySingleOrDefaultAsync(SsoTemplateQueries.GetDefaultByPageId, new { SsoPageId = ssoPageId });
        if (template is null) throw new NotFoundException("SsoTemplate", $"Default template for page {ssoPageId}");
        return EntityMapper.MapSsoTemplate(template);
    }

    public async Task<SsoTemplateResponse> CreateTemplateAsync(CreateSsoTemplateRequest request, long performedByUserId, CancellationToken ct = default)
    {
        if (IsDemoMode()) throw new ForbiddenException("La creación de plantillas SSO está deshabilitada en modo demo.");

        using var c = _db.CreateConnection();
        using var t = c.BeginTransaction();
        try
        {
            var page = await c.QuerySingleOrDefaultAsync(SsoPageQueries.GetById, new { Id = request.SsoPageId }, t);
            if (page is null)
                throw new NotFoundException("SsoPage", request.SsoPageId);

            SsoTemplateRules.EnsureRequiredFields((string?)page.PageType, request.HtmlTemplate);
            SsoTemplateRules.EnsureNoCss(request.CssTemplate, request.HtmlTemplate);

            var latestVersion = await c.ExecuteScalarAsync<int>(SsoTemplateQueries.GetLatestVersionByPageId, new { SsoPageId = request.SsoPageId }, t);
            var newVersion = latestVersion + 1;

            if (request.IsActive)
            {
                await c.ExecuteAsync(SsoTemplateQueries.SetActive, new { SsoPageId = request.SsoPageId }, t);
            }

            if (request.IsDefault)
            {
                await c.ExecuteAsync(SsoTemplateQueries.ClearDefaultByPageId, new { SsoPageId = request.SsoPageId, UserUpdate = performedByUserId }, t);
            }

            var id = await c.ExecuteScalarAsync<long>(SsoTemplateQueries.Create, new
            {
                request.SsoPageId,
                request.ParentTemplateId,
                request.Name,
                Version = newVersion,
                request.HtmlTemplate,
                CssTemplate = string.Empty,
                request.IsDefault,
                request.IsActive,
                UserRegistration = performedByUserId
            }, t);
            t.Commit();

            return await GetTemplateByIdAsync(id, ct);
        }
        catch
        {
            try { t.Rollback(); } catch { }
            throw;
        }
    }

    public async Task<SsoTemplateResponse> UpdateTemplateAsync(long id, UpdateSsoTemplateRequest request, long performedByUserId, CancellationToken ct = default)
    {
        if (IsDemoMode()) throw new ForbiddenException("La modificación de plantillas SSO está deshabilitada en modo demo (solo vista previa).");

        using var c = _db.CreateConnection();
        using var t = c.BeginTransaction();
        try
        {
            var existing = await c.QuerySingleOrDefaultAsync(SsoTemplateQueries.GetById, new { Id = id }, t);
            if (existing is null) throw new NotFoundException("SsoTemplate", id);

            var ssoPageId = Convert.ToInt64(existing.SsoPageId);
            var isDefault = request.IsDefault ?? Convert.ToBoolean(existing.IsDefault);
            var isActive = request.IsActive;

            var page = await c.QuerySingleOrDefaultAsync(SsoPageQueries.GetById, new { Id = ssoPageId }, t);
            if (page is null)
                throw new NotFoundException("SsoPage", ssoPageId);

            SsoTemplateRules.EnsureRequiredFields((string?)page.PageType, request.HtmlTemplate);
            SsoTemplateRules.EnsureNoCss(request.CssTemplate, request.HtmlTemplate);

            if (isActive)
            {
                await c.ExecuteAsync(SsoTemplateQueries.SetActive, new { SsoPageId = ssoPageId }, t);
            }

            if (isDefault)
            {
                await c.ExecuteAsync(SsoTemplateQueries.ClearDefaultByPageId, new { SsoPageId = ssoPageId, UserUpdate = performedByUserId }, t);
            }

            await c.ExecuteAsync(SsoTemplateQueries.Update, new
            {
                Id = id,
                request.Name,
                request.HtmlTemplate,
                CssTemplate = string.Empty,
                IsDefault = isDefault,
                IsActive = isActive,
                UserUpdate = performedByUserId
            }, t);
            t.Commit();

            return await GetTemplateByIdAsync(id, ct);
        }
        catch
        {
            try { t.Rollback(); } catch { }
            throw;
        }
    }

    public async Task DeleteTemplateAsync(long id, long performedByUserId, CancellationToken ct = default)
    {
        if (IsDemoMode()) throw new ForbiddenException("La eliminación de plantillas SSO está deshabilitada en modo demo.");

        using var c = _db.CreateConnection();
        using var t = c.BeginTransaction();
        try
        {
            var existing = await c.QuerySingleOrDefaultAsync(SsoTemplateQueries.GetById, new { Id = id }, t);
            if (existing is null) throw new NotFoundException("SsoTemplate", id);

            if (Convert.ToBoolean(existing.IsDefault))
                throw new DomainException("SSO_TEMPLATE_DEFAULT", "No se puede eliminar la plantilla predeterminada. Marca otra plantilla como predeterminada primero.");

            await c.ExecuteAsync(SsoTemplateQueries.SoftDelete, new { Id = id, UserUpdate = performedByUserId }, t);
            t.Commit();
        }
        catch
        {
            try { t.Rollback(); } catch { }
            throw;
        }
    }
}
