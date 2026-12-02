using System.Text.Json.Serialization;

namespace Auth0rize.Domain.ValueObjects;

/// <summary>
/// Notificación generada cuando un usuario inicia sesión (LOGIN_SUCCESS).
/// <see cref="Id"/> es el id del evento de autenticación, que permite abrir su detalle en Actividad.
/// </summary>
public sealed class LoginNotification
{
    public long Id { get; init; }
    public long? UserId { get; init; }
    public string UserName { get; init; } = string.Empty;
    public string UserEmail { get; init; } = string.Empty;
    public string UserFullName { get; init; } = string.Empty;
    public string UserTypeCode { get; init; } = "USER";
    public string ApplicationName { get; init; } = string.Empty;
    public string ApplicationClientId { get; init; } = string.Empty;
    public string DomainName { get; init; } = string.Empty;
    public string CompanyName { get; init; } = string.Empty;
    public string IpAddress { get; init; } = string.Empty;
    public string EventType { get; init; } = "LOGIN_SUCCESS";
    public DateTime RegistrationDate { get; init; }

    /// <summary>PLATFORM = login del dashboard administrativo; APPLICATION = app integrada; UNKNOWN = sin aplicación identificada.</summary>
    public string Source { get; init; } = "UNKNOWN";

    /// <summary>Dominios a los que pertenece el usuario que ingresó; se usa para acotar el envío a cada administrador.</summary>
    [JsonIgnore]
    public IReadOnlyList<long> DomainIds { get; init; } = Array.Empty<long>();
}
