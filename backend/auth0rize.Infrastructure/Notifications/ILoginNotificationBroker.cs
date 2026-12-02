using Auth0rize.Domain.ValueObjects;

namespace Auth0rize.Infrastructure.Notifications;

/// <summary>Reparte en tiempo real los ingresos detectados a las conexiones SSE abiertas.</summary>
public interface ILoginNotificationBroker
{
    void Publish(LoginNotification notification);

    /// <param name="filter">Si se indica, el suscriptor solo recibe los ingresos que cumplan la condición.</param>
    LoginNotificationSubscription Subscribe(Func<LoginNotification, bool>? filter = null);
}
