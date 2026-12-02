using Auth0rize.Domain.Enums;

namespace Auth0rize.Infrastructure.Audit;

public interface IAuditService
{
    /// <summary>Registra el evento y devuelve el id generado.</summary>
    Task<long> LogAuthenticationEventAsync(
        AuthenticationEventType eventType,
        bool success,
        long? userId = null,
        long? applicationId = null,
        long? domainId = null,
        long? companyId = null,
        string? ipAddress = null,
        string? userAgent = null,
        string? failureReason = null,
        CancellationToken cancellationToken = default);

    Task LogAdministrativeEventAsync(
        AdministrativeEventType eventType,
        long? userId = null,
        long? domainId = null,
        long? companyId = null,
        long? applicationId = null,
        long? targetUserId = null,
        string? entityType = null,
        string? entityId = null,
        string? description = null,
        string? ipAddress = null,
        string? userAgent = null,
        CancellationToken cancellationToken = default);
}
