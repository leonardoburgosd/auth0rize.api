using Auth0rize.Domain.ValueObjects;

namespace Auth0rize.Infrastructure.Notifications;

/// <summary>Reparte en tiempo real los ingresos detectados a las conexiones SSE abiertas.</summary>
public interface ILoginNotificationBroker
{
    void Publish(LoginNotification notification);

    LoginNotificationSubscription Subscribe();
}
