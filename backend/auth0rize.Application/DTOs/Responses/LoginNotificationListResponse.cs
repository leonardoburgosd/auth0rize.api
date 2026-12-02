using Auth0rize.Domain.ValueObjects;

namespace Auth0rize.Application.DTOs.Responses;

public sealed class LoginNotificationListResponse
{
    public IReadOnlyList<LoginNotification> Items { get; init; } = Array.Empty<LoginNotification>();

    /// <summary>Ingresos posteriores al instante indicado por el cliente en <c>since</c>.</summary>
    public int UnreadCount { get; init; }

    /// <summary>Total histórico de ingresos registrados.</summary>
    public int TotalCount { get; init; }
}
