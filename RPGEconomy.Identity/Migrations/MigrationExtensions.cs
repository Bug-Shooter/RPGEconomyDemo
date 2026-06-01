using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace RPGEconomy.Identity.Migrations;

public static class MigrationExtensions
{
    public static async Task InitializeIdentityAsync(this WebApplication app)
    {
        var connectionString = app.Configuration.GetConnectionString("IdentityConnection")
            ?? throw new InvalidOperationException("ConnectionStrings:IdentityConnection is required.");

        new MigrationRunner(connectionString).Run();

        using var scope = app.Services.CreateScope();
        var seeder = scope.ServiceProvider.GetRequiredService<BootstrapUserSeeder>();
        await seeder.SeedAsync();
    }
}
