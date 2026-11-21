using Auth0rize.Domain.Exceptions;
using System.Net;
using System.Text.Json;

namespace Auth0rize.Api.Middleware;

public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;
    private readonly IHostEnvironment _env;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger, IHostEnvironment env)
    {
        _next = next;
        _logger = logger;
        _env = env;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception: {Message}", ex.Message);
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, code, msg, errors) = exception switch
        {
            ValidationException v => (
                HttpStatusCode.UnprocessableEntity, v.Code, v.Message,
                (object?)v.Errors.ToDictionary(kvp => kvp.Key, kvp => (object)kvp.Value)),
            NotFoundException n => (HttpStatusCode.NotFound, n.Code, n.Message, (object?)null),
            UnauthorizedException u => (HttpStatusCode.Unauthorized, u.Code, u.Message, (object?)null),
            ForbiddenException f => (HttpStatusCode.Forbidden, f.Code, f.Message, (object?)null),
            ConflictException c => (HttpStatusCode.Conflict, c.Code, c.Message, (object?)null),
            DomainException d => (HttpStatusCode.BadRequest, d.Code, d.Message, (object?)null),
            _ => (HttpStatusCode.InternalServerError, "INTERNAL_ERROR", "An unexpected error occurred.", (object?)null)
        };

        if (_env.IsDevelopment() && exception.InnerException is not null)
        {
            msg = $"{msg} | {exception.InnerException.Message}";
        }

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;

        var response = new { success = false, message = msg, code, errors };
        await context.Response.WriteAsync(JsonSerializer.Serialize(response, JsonOptions));
    }
}
