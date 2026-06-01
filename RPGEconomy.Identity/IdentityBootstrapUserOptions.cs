namespace RPGEconomy.Identity;

public sealed class IdentityBootstrapUserOptions
{
    public const string SectionName = "IdentityBootstrapUser";

    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Email))
            throw new InvalidOperationException("IdentityBootstrapUser:Email is required.");

        if (string.IsNullOrWhiteSpace(Password))
            throw new InvalidOperationException("IdentityBootstrapUser:Password is required.");
    }
}
