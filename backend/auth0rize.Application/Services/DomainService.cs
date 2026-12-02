using Auth0rize.Application.DTOs.Requests;
using Auth0rize.Application.DTOs.Responses;
using Auth0rize.Application.Interfaces;
using Auth0rize.Application.Mapping;
using Auth0rize.Domain.Exceptions;
using Auth0rize.Domain.ValueObjects;
using Auth0rize.Infrastructure.Data;
using Auth0rize.Infrastructure.Data.Queries;
using Dapper;
using Microsoft.Extensions.Configuration;

namespace Auth0rize.Application.Services;

public sealed class DomainService : IDomainService
{
    private readonly IPostgresConnectionFactory _db;
    private readonly IConfiguration _configuration;

    public DomainService(IPostgresConnectionFactory db, IConfiguration configuration)
    {
        _db = db;
        _configuration = configuration;
    }

    private bool IsDemoMode() => _configuration.GetValue<bool>("Demo:Enabled");

    public async Task<DomainResponse> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        using var c = _db.CreateConnection();
        var d = await c.QuerySingleOrDefaultAsync(DomainQueries.GetById, new { Id = id });
        if (d is null) throw new NotFoundException("Domain", id);
        return EntityMapper.MapDomain(d);
    }

    public async Task<DomainResponse> GetByCodeAsync(Guid code, CancellationToken cancellationToken = default)
    {
        using var c = _db.CreateConnection();
        var d = await c.QuerySingleOrDefaultAsync(DomainQueries.GetByCode, new { Code = code });
        if (d is null) throw new NotFoundException("Domain", code);
        return EntityMapper.MapDomain(d);
    }

    public async Task<DomainResponse> GetByEmailDomainAsync(string emailDomain, CancellationToken cancellationToken = default)
    {
        using var c = _db.CreateConnection();
        var d = await c.QuerySingleOrDefaultAsync(DomainQueries.GetByEmailDomain, new { EmailDomain = emailDomain });
        if (d is null) throw new NotFoundException("Domain", emailDomain);
        return EntityMapper.MapDomain(d);
    }

    public async Task<PagedResponse<DomainResponse>> GetPagedAsync(PaginationParams pagination, CancellationToken cancellationToken = default)
    {
        using var c = _db.CreateConnection();
        var off = (pagination.Page - 1) * pagination.PageSize;
        var hasSearch = !string.IsNullOrEmpty(pagination.Search);

        var (items, total) = hasSearch
            ? (
                (await c.QueryAsync(DomainQueries.GetPaged, new { SearchPattern = $"%{pagination.Search}%", PageSize = pagination.PageSize, Offset = off })).ToList(),
                await c.ExecuteScalarAsync<long>(DomainQueries.CountPaged, new { SearchPattern = $"%{pagination.Search}%" })
              )
            : (
                (await c.QueryAsync(DomainQueries.GetPagedNoSearch, new { PageSize = pagination.PageSize, Offset = off })).ToList(),
                await c.ExecuteScalarAsync<long>(DomainQueries.CountPagedNoSearch)
              );

        return new PagedResponse<DomainResponse>
        {
            Items = items.Select(d => (DomainResponse)EntityMapper.MapDomain(d)).ToList(),
            Page = pagination.Page, PageSize = pagination.PageSize,
            TotalItems = total, TotalPages = (int)Math.Ceiling((double)total / pagination.PageSize)
        };
    }

    public async Task<DomainResponse> CreateAsync(CreateDomainRequest request, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default)
    {
        using var c = _db.CreateConnection(); using var t = c.BeginTransaction();
        try
        {
            if (await c.ExecuteScalarAsync<bool>(DomainQueries.NameExists, new { request.Name, ExcludeId = (long?)null }, t))
                throw new ConflictException("Domain", $"Name '{request.Name}' already exists.");
            if (await c.ExecuteScalarAsync<bool>(DomainQueries.EmailDomainExists, new { request.EmailDomain, ExcludeId = (long?)null }, t))
                throw new ConflictException("Domain", $"Email domain '{request.EmailDomain}' already exists.");
            var id = await c.ExecuteScalarAsync<long>(DomainQueries.Create, new { request.Name, request.Description, request.EmailDomain, LogoUrl = DomainLogoRules.Normalize(request.LogoUrl), request.IsActive, UserRegistration = performedByUserId }, t);
            await c.ExecuteAsync(SsoPageQueries.CreateDefaultForDomain, new { DomainId = id, UserRegistration = performedByUserId }, t);
            await c.ExecuteAsync(SsoTemplateQueries.CloneDefaultForDomain, new { DomainId = id, UserRegistration = performedByUserId }, t);
            t.Commit();
            return await GetByIdAsync(id, cancellationToken);
        }
        catch { try { t.Rollback(); } catch { } throw; }
    }

    public async Task<DomainResponse> UpdateAsync(long id, UpdateDomainRequest request, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default)
    {
        if (IsDemoMode()) throw new ForbiddenException("La modificación de dominios está deshabilitada en modo demo.");

        using var c = _db.CreateConnection(); using var t = c.BeginTransaction();
        try
        {
            var ex = await c.QuerySingleOrDefaultAsync(DomainQueries.GetById, new { Id = id }, t);
            if (ex is null) throw new NotFoundException("Domain", id);
            if (await c.ExecuteScalarAsync<bool>(DomainQueries.NameExists, new { request.Name, ExcludeId = (long?)id }, t))
                throw new ConflictException("Domain", $"Name '{request.Name}' already exists.");
            await c.ExecuteAsync(DomainQueries.Update, new { Id = id, request.Name, request.Description, request.EmailDomain, LogoUrl = DomainLogoRules.Normalize(request.LogoUrl), request.IsActive, UserUpdate = performedByUserId }, t);
            t.Commit();
            return await GetByIdAsync(id, cancellationToken);
        }
        catch { try { t.Rollback(); } catch { } throw; }
    }

    public async Task DeleteAsync(long id, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default)
    {
        if (IsDemoMode()) throw new ForbiddenException("La eliminación de dominios está deshabilitada en modo demo.");

        using var c = _db.CreateConnection(); using var t = c.BeginTransaction();
        try
        {
            var ex = await c.QuerySingleOrDefaultAsync(DomainQueries.GetById, new { Id = id }, t);
            if (ex is null) throw new NotFoundException("Domain", id);
            await c.ExecuteAsync(DomainQueries.SoftDelete, new { Id = id, UserDeleted = performedByUserId }, t);
            t.Commit();
        }
        catch { try { t.Rollback(); } catch { } throw; }
    }

    public async Task AssignUserAsync(AssignDomainRequest request, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default)
    {
        using var c = _db.CreateConnection(); using var t = c.BeginTransaction();
        try
        {
            if (!await c.ExecuteScalarAsync<bool>(UserQueries.ExistsById, new { Id = request.UserId }, t)) throw new NotFoundException("User", request.UserId);
            if (!await c.ExecuteScalarAsync<bool>(DomainQueries.ExistsById, new { Id = request.DomainId }, t)) throw new NotFoundException("Domain", request.DomainId);
            if (await c.ExecuteScalarAsync<bool>(UserDomainQueries.Exists, new { request.UserId, request.DomainId }, t))
                throw new ConflictException("UserDomain", "User is already assigned to this domain.");
            await c.ExecuteAsync(UserDomainQueries.Create, new { request.UserId, request.DomainId, request.RoleId, IsActive = true, UserRegistration = performedByUserId }, t);
            t.Commit();
        }
        catch { try { t.Rollback(); } catch { } throw; }
    }

    public async Task RemoveUserAsync(long userId, long domainId, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default)
    {
        using var c = _db.CreateConnection(); using var t = c.BeginTransaction();
        try
        {
            if (!await c.ExecuteScalarAsync<bool>(UserDomainQueries.Exists, new { UserId = userId, DomainId = domainId }, t))
                throw new NotFoundException("UserDomain", $"{userId}-{domainId}");
            await c.ExecuteAsync(UserDomainQueries.SoftDelete, new { UserId = userId, DomainId = domainId, UserDeleted = performedByUserId }, t);
            t.Commit();
        }
        catch { try { t.Rollback(); } catch { } throw; }
    }

    public async Task<PagedResponse<object>> GetUsersAsync(long domainId, PaginationParams pagination, CancellationToken cancellationToken = default)
    {
        using var c = _db.CreateConnection();
        var off = (pagination.Page - 1) * pagination.PageSize;
        var items = (await c.QueryAsync(UserDomainQueries.GetPagedByDomainId, new { DomainId = domainId, pagination.PageSize, Offset = off })).ToList();
        var total = await c.ExecuteScalarAsync<long>(UserDomainQueries.CountPagedByDomainId, new { DomainId = domainId });
        return new PagedResponse<object> { Items = items, Page = pagination.Page, PageSize = pagination.PageSize, TotalItems = total, TotalPages = (int)Math.Ceiling((double)total / pagination.PageSize) };
    }
}
