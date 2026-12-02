using Auth0rize.Application.DTOs.Requests;
using Auth0rize.Application.DTOs.Responses;
using Auth0rize.Application.Interfaces;
using Auth0rize.Domain.Entities;
using Auth0rize.Domain.Exceptions;
using Auth0rize.Domain.ValueObjects;
using Auth0rize.Infrastructure.Data;
using Dapper;
using Microsoft.Extensions.Configuration;

namespace Auth0rize.Application.Services;

public sealed class CompanyService : ICompanyService
{
    private readonly IPostgresConnectionFactory _db;
    private readonly IConfiguration _configuration;
    public CompanyService(IPostgresConnectionFactory db, IConfiguration configuration)
    {
        _db = db;
        _configuration = configuration;
    }

    private bool IsDemoMode() => _configuration.GetValue<bool>("Demo:Enabled");

    public async Task<CompanyResponse> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var company = await connection.QuerySingleOrDefaultAsync<Company>("SELECT * FROM organization.company WHERE id = @Id AND isdeleted = false", new { Id = id });
        if (company is null) throw new NotFoundException("Company", id);
        return new CompanyResponse { Id = company.Id, Code = company.Code, DomainId = company.DomainId, Name = company.Name, Description = company.Description, IsActive = company.IsActive };
    }

    public async Task<CompanyResponse> GetByCodeAsync(Guid code, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var company = await connection.QuerySingleOrDefaultAsync<Company>("SELECT * FROM organization.company WHERE code = @Code AND isdeleted = false", new { Code = code });
        if (company is null) throw new NotFoundException("Company", code);
        return new CompanyResponse { Id = company.Id, Code = company.Code, DomainId = company.DomainId, Name = company.Name, Description = company.Description, IsActive = company.IsActive };
    }

    public async Task<PagedResponse<CompanyResponse>> GetByDomainIdAsync(long domainId, PaginationParams pagination, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var totalItems = await connection.ExecuteScalarAsync<long>("SELECT COUNT(*) FROM organization.company WHERE domainid = @DomainId AND isdeleted = false", new { DomainId = domainId });
        var companies = await connection.QueryAsync<Company>("SELECT * FROM organization.company WHERE domainid = @DomainId AND isdeleted = false ORDER BY name LIMIT @Limit OFFSET @Offset", new { DomainId = domainId, Limit = pagination.PageSize, Offset = (pagination.Page - 1) * pagination.PageSize });
        return new PagedResponse<CompanyResponse> { Items = companies.Select(c => new CompanyResponse { Id = c.Id, Code = c.Code, DomainId = c.DomainId, Name = c.Name, Description = c.Description, IsActive = c.IsActive }).ToList(), Page = pagination.Page, PageSize = pagination.PageSize, TotalItems = totalItems, TotalPages = (int)Math.Ceiling((double)totalItems / pagination.PageSize) };
    }

    public async Task<CompanyResponse> CreateAsync(CreateCompanyRequest request, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var code = Guid.NewGuid();
        await connection.ExecuteAsync("INSERT INTO organization.company (code, domainid, name, description, isactive, isdeleted) VALUES (@Code, @DomainId, @Name, @Description, @IsActive, false)", new { Code = code, request.DomainId, request.Name, request.Description, request.IsActive });
        return await GetByCodeAsync(code, cancellationToken);
    }

    public async Task<CompanyResponse> UpdateAsync(long id, UpdateCompanyRequest request, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default)
    {
        if (IsDemoMode()) throw new ForbiddenException("La modificación de empresas está deshabilitada en modo demo.");

        using var connection = _db.CreateConnection();
        var company = await connection.QuerySingleOrDefaultAsync<Company>("SELECT * FROM organization.company WHERE id = @Id AND isdeleted = false", new { Id = id });
        if (company is null) throw new NotFoundException("Company", id);
        await connection.ExecuteAsync("UPDATE organization.company SET name = @Name, description = @Description, isactive = @IsActive WHERE id = @Id", new { request.Name, request.Description, request.IsActive, Id = id });
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task DeleteAsync(long id, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default)
    {
        if (IsDemoMode()) throw new ForbiddenException("La eliminación de empresas está deshabilitada en modo demo.");

        using var connection = _db.CreateConnection();
        var affected = await connection.ExecuteAsync("UPDATE organization.company SET isdeleted = true WHERE id = @Id", new { Id = id });
        if (affected == 0) throw new NotFoundException("Company", id);
    }

    public async Task AssignUserAsync(AssignCompanyRequest request, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(
            @"INSERT INTO security.usercompany (userid, companyid, roleid, accesslevel, isactive, isdeleted)
              VALUES (@UserId, @CompanyId, @RoleId, @AccessLevel, true, false)
              ON CONFLICT (userid, companyid) DO UPDATE SET roleid = COALESCE(@RoleId, roleid), accesslevel = COALESCE(@AccessLevel, accesslevel), isactive = true, isdeleted = false",
            new { request.UserId, request.CompanyId, request.RoleId, request.AccessLevel });
    }

    public async Task UpdateUserAsync(UpdateCompanyUserRequest request, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync("UPDATE security.usercompany SET roleid = COALESCE(@RoleId, roleid), accesslevel = COALESCE(@AccessLevel, accesslevel) WHERE userid = @UserId AND companyid = @CompanyId AND isdeleted = false",
            new { request.UserId, request.CompanyId, request.RoleId, request.AccessLevel });
    }

    public async Task RemoveUserAsync(long userId, long companyId, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync("UPDATE security.usercompany SET isdeleted = true WHERE userid = @UserId AND companyid = @CompanyId", new { UserId = userId, CompanyId = companyId });
    }

    public async Task<PagedResponse<object>> GetUsersAsync(long companyId, PaginationParams pagination, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var totalItems = await connection.ExecuteScalarAsync<long>("SELECT COUNT(*) FROM security.usercompany uc INNER JOIN security.user u ON u.id = uc.userid WHERE uc.companyid = @CompanyId AND uc.isdeleted = false", new { CompanyId = companyId });
        var users = await connection.QueryAsync("SELECT u.* FROM security.user u INNER JOIN security.usercompany uc ON uc.userid = u.id WHERE uc.companyid = @CompanyId AND uc.isdeleted = false ORDER BY u.firstname LIMIT @Limit OFFSET @Offset", new { CompanyId = companyId, Limit = pagination.PageSize, Offset = (pagination.Page - 1) * pagination.PageSize });
        return new PagedResponse<object> { Items = users.Cast<object>().ToList(), Page = pagination.Page, PageSize = pagination.PageSize, TotalItems = totalItems, TotalPages = (int)Math.Ceiling((double)totalItems / pagination.PageSize) };
    }
}
