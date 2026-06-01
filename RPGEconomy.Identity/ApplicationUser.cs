using Microsoft.AspNetCore.Identity;

namespace RPGEconomy.Identity;

public sealed class ApplicationUser : IdentityUser<int>
{
    public bool IsActive { get; set; } = true;
}
