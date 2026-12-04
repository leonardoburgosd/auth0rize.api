using Auth0rize.Application.DTOs.Responses;

namespace Auth0rize.Application.Interfaces;

public interface IPublicSsoService
{
    /// <summary>
    /// Resuelve el diseño del SSO para el cliente y/o dominio indicados. No exige
    /// autenticación: el portal lo consulta antes de mostrar la pantalla de login.
    /// </summary>
    Task<PublicSsoConfigResponse> GetConfigAsync(
        string? clientId,
        long? domainId,
        string? domain,
        CancellationToken cancellationToken = default);
}
