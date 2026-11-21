namespace Auth0rize.Infrastructure.Data.Queries;

public static class SetupQueries
{
    public const string GetSystemConfiguration = @"
        SELECT sc.Id, sc.IsInitialized, sc.InitializationDate,
               sc.SystemOwnerId, sc.RequireOwnerMfa,
               sc.RequireEmailConfirmation, sc.RegistrationDate, sc.DateUpdate
        FROM security.SystemConfiguration sc
        WHERE sc.Id = 1";

    public const string CreateSystemConfiguration = @"
        INSERT INTO security.SystemConfiguration
            (Id, IsInitialized, InitializationDate, SystemOwnerId,
             RequireOwnerMfa, RequireEmailConfirmation)
        VALUES
            (1, @IsInitialized, @InitializationDate, @SystemOwnerId,
             @RequireOwnerMfa, @RequireEmailConfirmation)";

    public const string UpdateSystemConfiguration = @"
        UPDATE security.SystemConfiguration
        SET IsInitialized = @IsInitialized,
            InitializationDate = @InitializationDate,
            SystemOwnerId = @SystemOwnerId,
            RequireOwnerMfa = @RequireOwnerMfa,
            RequireEmailConfirmation = @RequireEmailConfirmation,
            DateUpdate = NOW()
        WHERE Id = 1";

    public const string SetSystemOwner = @"
        UPDATE security.SystemConfiguration
        SET SystemOwnerId = @SystemOwnerId, DateUpdate = NOW()
        WHERE Id = 1";

    public const string IsSystemOwner = @"
        SELECT COUNT(1)
        FROM security.SystemConfiguration
        WHERE Id = 1 AND SystemOwnerId = @UserId";

    public const string GetSystemOwnerId = @"
        SELECT SystemOwnerId
        FROM security.SystemConfiguration
        WHERE Id = 1";
}
