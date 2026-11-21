using Auth0rize.Application.DTOs.Requests;
using Auth0rize.Application.DTOs.Responses;
using Auth0rize.Domain.ValueObjects;

namespace Auth0rize.Application.Interfaces;

public interface ICompanyService
{
    Task<CompanyResponse> GetByIdAsync(long id, CancellationToken cancellationToken = default);
    Task<CompanyResponse> GetByCodeAsync(Guid code, CancellationToken cancellationToken = default);
    Task<PagedResponse<CompanyResponse>> GetByDomainIdAsync(long domainId, PaginationParams pagination, CancellationToken cancellationToken = default);
    Task<CompanyResponse> CreateAsync(CreateCompanyRequest request, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default);
    Task<CompanyResponse> UpdateAsync(long id, UpdateCompanyRequest request, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default);
    Task DeleteAsync(long id, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default);
    Task AssignUserAsync(AssignCompanyRequest request, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default);
    Task UpdateUserAsync(UpdateCompanyUserRequest request, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default);
    Task RemoveUserAsync(long userId, long companyId, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default);
    Task<PagedResponse<object>> GetUsersAsync(long companyId, PaginationParams pagination, CancellationToken cancellationToken = default);
}
