namespace RPGEconomy.Identity.Persistence.Queries;

internal static class UserQueries
{
    public const string Insert = """
        INSERT INTO users (
            user_name,
            normalized_user_name,
            email,
            normalized_email,
            email_confirmed,
            password_hash,
            security_stamp,
            concurrency_stamp,
            is_active
        )
        VALUES (
            @UserName,
            @NormalizedUserName,
            @Email,
            @NormalizedEmail,
            @EmailConfirmed,
            @PasswordHash,
            @SecurityStamp,
            @ConcurrencyStamp,
            @IsActive
        )
        RETURNING id;
        """;

    public const string Update = """
        UPDATE users
        SET user_name = @UserName,
            normalized_user_name = @NormalizedUserName,
            email = @Email,
            normalized_email = @NormalizedEmail,
            email_confirmed = @EmailConfirmed,
            password_hash = @PasswordHash,
            security_stamp = @SecurityStamp,
            concurrency_stamp = @ConcurrencyStamp,
            is_active = @IsActive
        WHERE id = @Id;
        """;

    public const string Delete = """
        DELETE FROM users
        WHERE id = @Id;
        """;

    public const string SelectById = """
        SELECT id AS Id,
               user_name AS UserName,
               normalized_user_name AS NormalizedUserName,
               email AS Email,
               normalized_email AS NormalizedEmail,
               email_confirmed AS EmailConfirmed,
               password_hash AS PasswordHash,
               security_stamp AS SecurityStamp,
               concurrency_stamp AS ConcurrencyStamp,
               is_active AS IsActive
        FROM users
        WHERE id = @Id;
        """;

    public const string SelectByNormalizedUserName = """
        SELECT id AS Id,
               user_name AS UserName,
               normalized_user_name AS NormalizedUserName,
               email AS Email,
               normalized_email AS NormalizedEmail,
               email_confirmed AS EmailConfirmed,
               password_hash AS PasswordHash,
               security_stamp AS SecurityStamp,
               concurrency_stamp AS ConcurrencyStamp,
               is_active AS IsActive
        FROM users
        WHERE normalized_user_name = @NormalizedUserName;
        """;

    public const string SelectByNormalizedEmail = """
        SELECT id AS Id,
               user_name AS UserName,
               normalized_user_name AS NormalizedUserName,
               email AS Email,
               normalized_email AS NormalizedEmail,
               email_confirmed AS EmailConfirmed,
               password_hash AS PasswordHash,
               security_stamp AS SecurityStamp,
               concurrency_stamp AS ConcurrencyStamp,
               is_active AS IsActive
        FROM users
        WHERE normalized_email = @NormalizedEmail;
        """;
}
