namespace Auth0rize.Application.DTOs.Responses;

public sealed class CompanyResponse
{
    public long Id { get; init; }
    public Guid Code { get; init; }
    public long DomainId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public DateTime RegistrationDate { get; init; }
}
