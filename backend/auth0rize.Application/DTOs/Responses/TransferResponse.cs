namespace Auth0rize.Application.DTOs.Responses;

public sealed class TransferResponse
{
    public Guid Id { get; init; }
    public long FromUserId { get; init; }
    public long ToUserId { get; init; }
    public string Status { get; init; } = string.Empty;
    public DateTime RequestedDate { get; init; }
    public DateTime? FromUserConfirmedDate { get; init; }
    public DateTime? ToUserConfirmedDate { get; init; }
    public DateTime ExpirationDate { get; init; }
    public DateTime? CompletedDate { get; init; }
    public string? Reason { get; init; }
}
