namespace Auth0rize.Domain.Enums;

public enum TransferStatus
{
    Pending = 0,
    ConfirmedByOwner = 1,
    ConfirmedByTarget = 2,
    Completed = 3,
    Cancelled = 4,
    Expired = 5
}
