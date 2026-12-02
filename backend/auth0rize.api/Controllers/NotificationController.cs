using System.Security.Claims;
using System.Text.Json;
using Auth0rize.Application.DTOs.Responses;
using Auth0rize.Application.Interfaces;
using Auth0rize.Domain.ValueObjects;
using Auth0rize.Infrastructure.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Auth0rize.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
[Authorize(Policy = "notifications.read")]
public sealed class NotificationController : ControllerBase
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly INotificationQueryService _notificationQueryService;
    private readonly ILoginNotificationBroker _broker;

    public NotificationController(
        INotificationQueryService notificationQueryService,
        ILoginNotificationBroker broker)
    {
        _notificationQueryService = notificationQueryService;
        _broker = broker;
    }

    /// <summary>
    /// Últimos ingresos registrados (máximo 15) y total sin leer desde <paramref name="since"/>.
    /// El superadministrador ve todo; el administrador solo los usuarios de sus dominios.
    /// </summary>
    [HttpGet("logins")]
    [ProducesResponseType(typeof(ApiResponse<LoginNotificationListResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetLoginNotifications(
        [FromQuery] int limit = 15,
        [FromQuery] DateTime? since = null,
        CancellationToken cancellationToken = default)
    {
        var scope = await ResolveScopeAsync(cancellationToken);
        if (scope is null) return Forbid();

        var result = await _notificationQueryService.GetLoginNotificationsAsync(scope, limit, since, cancellationToken);
        return Ok(ApiResponse<LoginNotificationListResponse>.Ok(result));
    }

    /// <summary>Historial completo de ingresos, paginado, para la página de Notificaciones.</summary>
    [HttpGet("logins/all")]
    [ProducesResponseType(typeof(ApiResponse<PagedResponse<LoginNotification>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllLoginNotifications(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var scope = await ResolveScopeAsync(cancellationToken);
        if (scope is null) return Forbid();

        var result = await _notificationQueryService.GetLoginNotificationsPageAsync(scope, page, pageSize, cancellationToken);
        return Ok(ApiResponse<PagedResponse<LoginNotification>>.Ok(result));
    }

    /// <summary>Flujo SSE con los ingresos detectados en tiempo real mientras la conexión siga abierta.</summary>
    [HttpGet("logins/stream")]
    public async Task StreamLoginNotifications(CancellationToken cancellationToken)
    {
        var scope = await ResolveScopeAsync(cancellationToken);
        if (scope is null)
        {
            Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        Response.StatusCode = StatusCodes.Status200OK;
        Response.ContentType = "text/event-stream; charset=utf-8";
        Response.Headers["Cache-Control"] = "no-cache, no-store";
        Response.Headers["X-Accel-Buffering"] = "no";

        // Cada conexión recibe únicamente los ingresos que su alcance permite.
        using var subscription = _broker.Subscribe(scope.Allows);

        try
        {
            await Response.WriteAsync(": connected\n\n", cancellationToken);
            await Response.Body.FlushAsync(cancellationToken);

            while (!cancellationToken.IsCancellationRequested)
            {
                using var waitCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                waitCts.CancelAfter(TimeSpan.FromSeconds(20));

                var hasData = false;
                try
                {
                    hasData = await subscription.Reader.WaitToReadAsync(waitCts.Token);
                }
                catch (OperationCanceledException)
                {
                    if (cancellationToken.IsCancellationRequested) break;
                }

                if (hasData)
                {
                    while (subscription.Reader.TryRead(out var notification))
                    {
                        var payload = JsonSerializer.Serialize(notification, JsonOptions);
                        await Response.WriteAsync($"event: login\ndata: {payload}\n\n", cancellationToken);
                    }
                }
                else
                {
                    // Mantiene viva la conexión a través de proxies que cierran respuestas inactivas.
                    await Response.WriteAsync(": ping\n\n", cancellationToken);
                }

                await Response.Body.FlushAsync(cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
            // El cliente cerró el stream.
        }
        catch (IOException)
        {
            // Conexión perdida con el cliente.
        }
    }

    private async Task<NotificationAccessScope?> ResolveScopeAsync(CancellationToken cancellationToken)
    {
        var userId = GetUserId(User);
        if (userId is null) return null;

        return await _notificationQueryService.ResolveScopeAsync(userId.Value, IsSuperAdmin(User), cancellationToken);
    }

    private static long? GetUserId(ClaimsPrincipal user)
    {
        var raw = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");
        return long.TryParse(raw, out var userId) ? userId : null;
    }

    private static bool IsSuperAdmin(ClaimsPrincipal user) =>
        user.HasClaim(claim => claim.Type == "is_system_owner" && claim.Value == "true") ||
        user.HasClaim(claim => claim.Type == "user_type" &&
            string.Equals(claim.Value, "SUPERADMIN", StringComparison.OrdinalIgnoreCase));
}
