namespace Auth0rize.Infrastructure.Data.Queries;

public static class TransferQueries
{
    public const string GetById = @"
        SELECT at.Id, at.FromUserId, at.ToUserId, at.Status,
               at.RequestedDate, at.FromUserConfirmedDate, at.ToUserConfirmedDate,
               at.ExpirationDate, at.CompletedDate, at.CancelledDate, at.Reason
        FROM security.AdministratorTransfer at
        WHERE at.Id = @Id";

    public const string GetPendingByFromUserId = @"
        SELECT at.Id, at.FromUserId, at.ToUserId, at.Status,
               at.RequestedDate, at.ExpirationDate, at.Reason
        FROM security.AdministratorTransfer at
        WHERE at.FromUserId = @FromUserId
          AND at.Status IN ('PENDING', 'CONFIRMED_BY_OWNER', 'CONFIRMED_BY_TARGET')
        ORDER BY at.RequestedDate DESC
        LIMIT 1";

    public const string Create = @"
        INSERT INTO security.AdministratorTransfer
            (Id, FromUserId, ToUserId, Status, ExpirationDate, Reason)
        VALUES
            (@Id, @FromUserId, @ToUserId, 'PENDING', @ExpirationDate, @Reason)";

    public const string ConfirmByOwner = @"
        UPDATE security.AdministratorTransfer
        SET Status = 'CONFIRMED_BY_OWNER', FromUserConfirmedDate = NOW()
        WHERE Id = @Id AND Status = 'PENDING'";

    public const string ConfirmByTarget = @"
        UPDATE security.AdministratorTransfer
        SET Status = 'CONFIRMED_BY_TARGET', ToUserConfirmedDate = NOW()
        WHERE Id = @Id AND Status = 'CONFIRMED_BY_OWNER'";

    public const string Complete = @"
        UPDATE security.AdministratorTransfer
        SET Status = 'COMPLETED', CompletedDate = NOW()
        WHERE Id = @Id AND Status = 'CONFIRMED_BY_TARGET'";

    public const string Cancel = @"
        UPDATE security.AdministratorTransfer
        SET Status = 'CANCELLED', CancelledDate = NOW()
        WHERE Id = @Id AND Status IN ('PENDING', 'CONFIRMED_BY_OWNER', 'CONFIRMED_BY_TARGET')";

    public const string GetPendingTransfers = @"
        SELECT at.Id, at.FromUserId, at.ToUserId, at.Status,
               at.RequestedDate, at.ExpirationDate, at.Reason
        FROM security.AdministratorTransfer at
        WHERE at.Status IN ('PENDING', 'CONFIRMED_BY_OWNER', 'CONFIRMED_BY_TARGET')
          AND (at.FromUserId = @UserId OR at.ToUserId = @UserId)
        ORDER BY at.RequestedDate ASC";

    public const string HasActiveTransfer = @"
        SELECT EXISTS (
            SELECT 1
            FROM security.AdministratorTransfer
            WHERE FromUserId = @UserId
              AND Status IN ('PENDING', 'CONFIRMED_BY_OWNER', 'CONFIRMED_BY_TARGET')
        )";

    public const string ExpireStaleTransfers = @"
        UPDATE security.AdministratorTransfer
        SET Status = 'EXPIRED', CancelledDate = NOW()
        WHERE Status IN ('PENDING', 'CONFIRMED_BY_OWNER', 'CONFIRMED_BY_TARGET')
          AND ExpirationDate < NOW()";
}
