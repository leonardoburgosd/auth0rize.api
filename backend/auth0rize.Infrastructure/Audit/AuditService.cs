using Dapper;
using Auth0rize.Domain.Enums;
using Auth0rize.Infrastructure.Data;
using Auth0rize.Infrastructure.Data.Queries;
using Auth0rize.Infrastructure.Notifications;
using Microsoft.Extensions.Logging;

namespace Auth0rize.Infrastructure.Audit;

public sealed class AuditService(
    IPostgresConnectionFactory db,
    ILoginNotificationBroker notificationBroker,
    ILogger<AuditService> logger) : IAuditService
{
    public async Task<long> LogAuthenticationEventAsync(
        AuthenticationEventType eventType,
        bool success,
        long? userId = null,
        long? applicationId = null,
        long? domainId = null,
        long? companyId = null,
        string? ipAddress = null,
        string? userAgent = null,
        string? failureReason = null,
        CancellationToken cancellationToken = default)
    {
        await using var connection = db.CreateConnection();
        var eventId = await connection.ExecuteScalarAsync<long>(
            AuditQueries.InsertAuthenticationEvent,
            new
            {
                UserId = userId,
                ApplicationId = applicationId,
                DomainId = domainId,
                CompanyId = companyId,
                EventType = eventType.ToString(),
                Success = success,
                IpAddress = ipAddress,
                UserAgent = userAgent,
                FailureReason = failureReason
            });

        if (eventType == AuthenticationEventType.LOGIN_SUCCESS ||
            eventType == AuthenticationEventType.LOGIN_FAILED ||
            eventType == AuthenticationEventType.LOGOUT)
        {
            await NotifyLoginAsync(connection, eventId);
        }

        return eventId;
    }

    /// <summary>Publica el ingreso en tiempo real sin afectar el resultado del registro de auditoría.</summary>
    private async Task NotifyLoginAsync(System.Data.IDbConnection connection, long eventId)
    {
        try
        {
            var row = await connection.QuerySingleOrDefaultAsync(
                NotificationQueries.GetLoginNotificationById, new { Id = eventId });

            if (row is null) return;

            notificationBroker.Publish(LoginNotificationMapper.Map(row));
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "No se pudo publicar la notificación del ingreso {EventId}.", eventId);
        }
    }

    public async Task LogAdministrativeEventAsync(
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
        CancellationToken cancellationToken = default)
    {
        await using var connection = db.CreateConnection();
        await connection.ExecuteAsync(
            AuditQueries.InsertAdministrativeEvent,
            new
            {
                UserId = userId,
                DomainId = domainId,
                CompanyId = companyId,
                ApplicationId = applicationId,
                TargetUserId = targetUserId,
                EventType = eventType.ToString(),
                EntityType = entityType,
                EntityId = entityId,
                Description = description,
                IpAddress = ipAddress,
                UserAgent = userAgent
            });
    }
}
