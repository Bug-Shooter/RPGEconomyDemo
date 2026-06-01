namespace RPGEconomy.Identity;

public interface IAuthService
{
    Task<AuthTokenResponse?> LoginAsync(string email, string password, CancellationToken cancellationToken = default);
}
