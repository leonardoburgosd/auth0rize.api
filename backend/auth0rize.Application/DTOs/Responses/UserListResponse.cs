namespace Auth0rize.Application.DTOs.Responses;

public sealed class UserListResponse
{
    public IReadOnlyList<UserResponse> Users { get; init; } = Array.Empty<UserResponse>();
    public int Page { get; init; }
    public int PageSize { get; init; }
    public long TotalItems { get; init; }
    public int TotalPages { get; init; }
}
