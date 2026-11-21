using Auth0rize.Application.DTOs.Requests;
using Auth0rize.Application.DTOs.Responses;

namespace Auth0rize.Application.Interfaces;

public interface IMfaApplicationService
{
    Task<MfaSetupResponse> SetupAsync(MfaSetupRequest request, CancellationToken cancellationToken = default);
    Task ConfirmAsync(MfaConfirmRequest request, CancellationToken cancellationToken = default);
    Task<MfaVerifyResponse> VerifyAsync(MfaVerifyRequest request, CancellationToken cancellationToken = default);
    Task DisableAsync(MfaDisableRequest request, CancellationToken cancellationToken = default);
    Task<MfaStatusResponse> GetStatusAsync(long userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MfaStatusResponse>> GetAllByUserIdAsync(long userId, CancellationToken cancellationToken = default);
}
