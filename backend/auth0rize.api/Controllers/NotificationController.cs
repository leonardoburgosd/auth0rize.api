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

    /// <summary>Últimos ingresos registrados (máximo 15) y total sin leer desde <paramref name="since"/>.</summary>
    [HttpGet("logins")]
    [Authorize(Policy = "audit.read")]
    [ProducesResponseType(typeof(ApiResponse<LoginNotificationListResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetLoginNotifications(
        [FromQuery] int limit = 15,
        [FromQuery] DateTime? since = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _notificationQueryService.GetLoginNotificationsAsync(limit, since, cancellationToken);
        return Ok(ApiResponse<LoginNotificationListResponse>.Ok(result));
    }

    /// <summary>Historial completo de ingresos, paginado, para la página de Notificaciones.</summary>
    [HttpGet("logins/all")]
    [Authorize(Policy = "audit.read")]
    [ProducesResponseType(typeof(ApiResponse<PagedResponse<LoginNotification>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllLoginNotifications(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _notificationQueryService.GetLoginNotificationsPageAsync(page, pageSize, cancellationToken);
        return Ok(ApiResponse<PagedResponse<LoginNotification>>.Ok(result));
    }

    /// <summary>Flujo SSE con los ingresos detectados en tiempo real mientras la conexión siga abierta.</summary>
    [HttpGet("logins/stream")]
    [Authorize(Policy = "audit.read")]
    public async Task StreamLoginNotifications(CancellationToken cancellationToken)
    {
        Response.StatusCode = StatusCodes.Status200OK;
        Response.ContentType = "text/event-stream; charset=utf-8";
        Response.Headers["Cache-Control"] = "no-cache, no-store";
        Response.Headers["X-Accel-Buffering"] = "no";

        using var subscription = _broker.Subscribe();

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
}
