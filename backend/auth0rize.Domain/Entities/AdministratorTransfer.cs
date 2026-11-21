namespace Auth0rize.Domain.Entities;

public class AdministratorTransfer
{
    public Guid Id { get; set; }
    public long FromUserId { get; set; }
    public long ToUserId { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime RequestedDate { get; set; }
    public DateTime? FromUserConfirmedDate { get; set; }
    public DateTime? ToUserConfirmedDate { get; set; }
    public DateTime ExpirationDate { get; set; }
    public DateTime? CompletedDate { get; set; }
    public DateTime? CancelledDate { get; set; }
    public string? Reason { get; set; }
}
