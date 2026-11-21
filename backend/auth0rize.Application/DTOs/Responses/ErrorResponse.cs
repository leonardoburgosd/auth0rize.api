namespace Auth0rize.Application.DTOs.Responses;

public sealed class ErrorResponse
{
    public string Code { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public IDictionary<string, string[]>? Errors { get; init; }
    public string? TraceId { get; init; }
}
