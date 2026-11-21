using Auth0rize.Application.DTOs.Requests;
using Auth0rize.Application.DTOs.Responses;

namespace Auth0rize.Application.Interfaces;

public interface ISetupService
{
    Task<SetupStatusResponse> GetStatusAsync(CancellationToken cancellationToken = default);
    Task<SetupInitializeResponse> InitializeAsync(SetupInitializeRequest request, CancellationToken cancellationToken = default);
    Task<SetupVerifyLinkResponse> VerifyLinkAsync(SetupVerifyLinkRequest request, CancellationToken cancellationToken = default);
    Task ConfirmMfaAsync(SetupConfirmMfaRequest request, CancellationToken cancellationToken = default);
}
