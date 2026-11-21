using Auth0rize.Application.DTOs.Requests;
using Auth0rize.Application.DTOs.Responses;

namespace Auth0rize.Application.Interfaces;

public interface ISsoService
{
    Task<SsoPageResponse> GetPageByIdAsync(long id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SsoPageResponse>> GetPagesByDomainIdAsync(long domainId, CancellationToken cancellationToken = default);
    Task<SsoPageResponse> CreatePageAsync(CreateSsoPageRequest request, long performedByUserId, CancellationToken cancellationToken = default);
    Task<SsoPageResponse> UpdatePageAsync(long id, UpdateSsoPageRequest request, long performedByUserId, CancellationToken cancellationToken = default);
    Task DeletePageAsync(long id, long performedByUserId, CancellationToken cancellationToken = default);
    Task<SsoPageResponse> GetActivePageByDomainAndTypeAsync(long domainId, string pageType, CancellationToken cancellationToken = default);
    Task<SsoTemplateResponse> GetTemplateByIdAsync(long id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SsoTemplateResponse>> GetTemplatesByPageIdAsync(long ssoPageId, CancellationToken cancellationToken = default);
    Task<SsoTemplateResponse> GetActiveTemplateByPageIdAsync(long ssoPageId, CancellationToken cancellationToken = default);
    Task<SsoTemplateResponse> GetDefaultTemplateByPageIdAsync(long ssoPageId, CancellationToken cancellationToken = default);
    Task<SsoTemplateResponse> CreateTemplateAsync(CreateSsoTemplateRequest request, long performedByUserId, CancellationToken cancellationToken = default);
    Task<SsoTemplateResponse> UpdateTemplateAsync(long id, UpdateSsoTemplateRequest request, long performedByUserId, CancellationToken cancellationToken = default);
    Task DeleteTemplateAsync(long id, long performedByUserId, CancellationToken cancellationToken = default);
}
