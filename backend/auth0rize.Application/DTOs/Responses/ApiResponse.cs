namespace Auth0rize.Application.DTOs.Responses;

public class ApiResponse
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public object? Data { get; set; }

    public static ApiResponse Ok(string? message = null, object? data = null)
        => new() { Success = true, Message = message, Data = data };

    public static ApiResponse Fail(string? message = null, object? data = null)
        => new() { Success = false, Message = message, Data = data };
}

public class ApiResponse<T>
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public T? Data { get; set; }

    public static ApiResponse<T> Ok(T data, string? message = null)
        => new() { Success = true, Message = message, Data = data };

    public static ApiResponse<T> Fail(string? message = null, T? data = default)
        => new() { Success = false, Message = message, Data = data };
}
