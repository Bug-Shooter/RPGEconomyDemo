using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace RPGEconomy.Identity;

public sealed class BootstrapUserSeeder
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IdentityBootstrapUserOptions _options;

    public BootstrapUserSeeder(
        UserManager<ApplicationUser> userManager,
        IOptions<IdentityBootstrapUserOptions> options)
    {
        _userManager = userManager;
        _options = options.Value;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var email = _options.Email.Trim();
        var existing = await _userManager.FindByEmailAsync(email);
        if (existing is not null)
            return;

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            IsActive = true
        };

        var result = await _userManager.CreateAsync(user, _options.Password);
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(error => error.Description));
            throw new InvalidOperationException($"Failed to create bootstrap identity user: {errors}");
        }
    }
}
