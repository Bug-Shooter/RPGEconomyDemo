using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace RPGEconomy.Identity.Tests;

internal static class IdentityServiceCollectionFactory
{
    public static ServiceProvider BuildServiceProvider()
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(RPGEconomy.Testing.TestConnectionStrings.GetSettingsPath(), optional: false, reloadOnChange: false)
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddIdentityAuth(configuration);

        return services.BuildServiceProvider();
    }
}
