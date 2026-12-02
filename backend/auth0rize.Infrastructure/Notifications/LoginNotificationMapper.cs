using Auth0rize.Domain.ValueObjects;

namespace Auth0rize.Infrastructure.Notifications;

public static class LoginNotificationMapper
{
    /// <summary>Convierte la fila de <c>NotificationQueries.GetLoginNotification*</c> en el DTO de notificación.</summary>
    public static LoginNotification Map(dynamic row) => new()
    {
        Id = row.Id,
        UserId = (long?)row.UserId,
        UserName = (string?)row.UserName ?? string.Empty,
        UserEmail = (string?)row.UserEmail ?? string.Empty,
        UserFullName = (string?)row.UserFullName ?? string.Empty,
        UserTypeCode = (string?)row.UserTypeCode ?? "USER",
        ApplicationName = (string?)row.ApplicationName ?? string.Empty,
        ApplicationClientId = (string?)row.ApplicationClientId ?? string.Empty,
        DomainName = (string?)row.DomainName ?? string.Empty,
        CompanyName = (string?)row.CompanyName ?? string.Empty,
        IpAddress = (string?)row.IpAddress ?? string.Empty,
        EventType = (string?)row.EventType ?? "LOGIN_SUCCESS",
        RegistrationDate = row.RegistrationDate,
        Source = (string?)row.Source ?? "UNKNOWN",
        DomainIds = (long[]?)row.DomainIds ?? Array.Empty<long>()
    };
}
