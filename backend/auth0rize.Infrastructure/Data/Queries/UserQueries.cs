namespace Auth0rize.Infrastructure.Data.Queries;

public static class UserQueries
{
    public const string GetById = """
        SELECT u.Id, u.UserTypeId, u.Email, u.UserName, u.PasswordHash,
               u.FirstName, u.LastName, u.IsActive, u.IsConfirmed,
               u.IsDoubleFactorActive, u.IsSystemOwner, u.IsDeleted,
               u.LastLoginDate, u.RegistrationDate,
               ut.Code AS UserTypeCode, ut.Name AS UserTypeName
        FROM security.user u
        INNER JOIN security.UserType ut ON ut.Id = u.UserTypeId
        WHERE u.Id = @Id AND u.IsDeleted = FALSE
        """;

    public const string GetByEmail = """
        SELECT u.Id, u.UserTypeId, u.Email, u.UserName, u.PasswordHash,
               u.FirstName, u.LastName, u.IsActive, u.IsConfirmed,
               u.IsDoubleFactorActive, u.IsSystemOwner, u.IsDeleted,
               u.LastLoginDate, u.RegistrationDate,
               ut.Code AS UserTypeCode, ut.Name AS UserTypeName
        FROM security.user u
        INNER JOIN security.UserType ut ON ut.Id = u.UserTypeId
        WHERE LOWER(u.Email) = LOWER(@Email) AND u.IsDeleted = FALSE
        """;

    public const string GetByUserName = """
        SELECT u.Id, u.UserTypeId, u.Email, u.UserName, u.PasswordHash,
               u.FirstName, u.LastName, u.IsActive, u.IsConfirmed,
               u.IsDoubleFactorActive, u.IsSystemOwner, u.IsDeleted,
               u.LastLoginDate, u.RegistrationDate,
               ut.Code AS UserTypeCode, ut.Name AS UserTypeName
        FROM security.user u
        INNER JOIN security.UserType ut ON ut.Id = u.UserTypeId
        WHERE LOWER(u.UserName) = LOWER(@UserName) AND u.IsDeleted = FALSE
        """;

    public const string GetPaged = """
        SELECT u.Id, u.UserTypeId, u.Email, u.UserName,
               u.FirstName, u.LastName, u.IsActive, u.IsConfirmed,
               u.IsDoubleFactorActive, u.IsSystemOwner,
               u.LastLoginDate, u.RegistrationDate,
               ut.Code AS UserTypeCode, ut.Name AS UserTypeName
        FROM security.user u
        INNER JOIN security.UserType ut ON ut.Id = u.UserTypeId
        WHERE u.IsDeleted = FALSE
          AND (@Search IS NULL
               OR LOWER(u.Email) LIKE LOWER(@SearchPattern)
               OR LOWER(u.FirstName) LIKE LOWER(@SearchPattern)
               OR LOWER(u.LastName) LIKE LOWER(@SearchPattern)
               OR LOWER(u.UserName) LIKE LOWER(@SearchPattern))
        ORDER BY u.RegistrationDate DESC
        LIMIT @PageSize OFFSET @Offset
        """;

    public const string CountPaged = """
        SELECT COUNT(*)
        FROM security.user u
        WHERE u.IsDeleted = FALSE
          AND (@Search IS NULL
               OR LOWER(u.Email) LIKE LOWER(@SearchPattern)
               OR LOWER(u.FirstName) LIKE LOWER(@SearchPattern)
               OR LOWER(u.LastName) LIKE LOWER(@SearchPattern)
               OR LOWER(u.UserName) LIKE LOWER(@SearchPattern))
        """;

    public const string Create = """
        INSERT INTO security.user
            (UserTypeId, Email, UserName, PasswordHash, FirstName, LastName,
             IsActive, IsConfirmed, IsDoubleFactorActive, IsSystemOwner,
             UserRegistration)
        VALUES
            (@UserTypeId, @Email, @UserName, @PasswordHash, @FirstName, @LastName,
             @IsActive, @IsConfirmed, @IsDoubleFactorActive, @IsSystemOwner,
             @UserRegistration)
        RETURNING Id
        """;

    public const string Update = """
        UPDATE security.user
        SET Email = @Email,
            UserName = @UserName,
            FirstName = @FirstName,
            LastName = @LastName,
            IsActive = @IsActive,
            IsConfirmed = @IsConfirmed,
            IsDoubleFactorActive = @IsDoubleFactorActive,
            UserUpdate = @UserUpdate,
            DateUpdate = NOW()
        WHERE Id = @Id AND IsDeleted = FALSE
        """;

    public const string UpdatePassword = """
        UPDATE security.user
        SET PasswordHash = @PasswordHash,
            UserUpdate = @UserUpdate,
            DateUpdate = NOW()
        WHERE Id = @Id AND IsDeleted = FALSE
        """;

    public const string UpdateLastLogin = """
        UPDATE security.user
        SET LastLoginDate = NOW()
        WHERE Id = @Id AND IsDeleted = FALSE
        """;

    public const string SoftDelete = """
        UPDATE security.user
        SET IsDeleted = TRUE,
            IsActive = FALSE,
            DateDeleted = NOW(),
            UserDeleted = @UserDeleted
        WHERE Id = @Id AND IsDeleted = FALSE
        """;

    public const string EmailExists = """
        SELECT COUNT(1)
        FROM security.user
        WHERE LOWER(Email) = LOWER(@Email) AND IsDeleted = FALSE
        """;

    public const string UserNameExists = """
        SELECT COUNT(1)
        FROM security.user
        WHERE LOWER(UserName) = LOWER(@UserName) AND IsDeleted = FALSE
        """;

    public const string ConfirmEmail = """
        UPDATE security.user
        SET IsConfirmed = TRUE,
            DateUpdate = NOW()
        WHERE Id = @Id AND IsDeleted = FALSE
        """;

    public const string DisableMfa = """
        UPDATE security.user
        SET IsDoubleFactorActive = FALSE,
            UserUpdate = @UserUpdate,
            DateUpdate = NOW()
        WHERE Id = @Id AND IsDeleted = FALSE
        """;

    public const string EnableMfa = """
        UPDATE security.user
        SET IsDoubleFactorActive = TRUE,
            UserUpdate = @UserUpdate,
            DateUpdate = NOW()
        WHERE Id = @Id AND IsDeleted = FALSE
        """;

    public const string GetSystemOwner = """
        SELECT u.Id, u.Email, u.FirstName, u.LastName
        FROM security.user u
        WHERE u.IsSystemOwner = TRUE AND u.IsDeleted = FALSE
        LIMIT 1
        """;

    public const string ExistsById = """
        SELECT COUNT(1)
        FROM security.user
        WHERE Id = @Id AND IsDeleted = FALSE
        """;
}
