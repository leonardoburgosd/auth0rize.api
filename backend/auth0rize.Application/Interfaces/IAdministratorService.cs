using Auth0rize.Application.DTOs.Requests;
using Auth0rize.Application.DTOs.Responses;

namespace Auth0rize.Application.Interfaces;

public interface IAdministratorService
{
    Task<UserResponse> CreateAsync(CreateAdministratorRequest request, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UserResponse>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<UserResponse> GetByIdAsync(long id, CancellationToken cancellationToken = default);
    Task DeleteAsync(long id, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default);
    Task DisableAsync(long id, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default);
    Task EnableAsync(long id, long performedByUserId, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default);
}
