namespace Auth0rize.Application.DTOs.Responses;

public sealed class UserResponse
{
    public long Id { get; init; }
    public short UserTypeId { get; init; }
    public string UserTypeCode { get; init; } = string.Empty;
    public string UserTypeName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string UserName { get; init; } = string.Empty;
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public bool IsConfirmed { get; init; }
    public bool IsDoubleFactorActive { get; init; }
    public bool IsSystemOwner { get; init; }
    public DateTime? LastLoginDate { get; init; }
    public DateTime RegistrationDate { get; init; }
    public IReadOnlyList<UserApplicationResponse> Applications { get; init; } = Array.Empty<UserApplicationResponse>();
}
