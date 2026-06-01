using Microsoft.Extensions.Configuration;

namespace RPGEconomy.Infrastructure.Caching;

public sealed record RedisCacheSettings(
    bool Enabled,
    string InstanceName,
    int CatalogTtlMinutes)
{
    private const int DefaultCatalogTtlMinutes = 10;
    private const string DefaultInstanceName = "rpgeconomy:";

    public TimeSpan CatalogTtl =>
        TimeSpan.FromMinutes(CatalogTtlMinutes > 0 ? CatalogTtlMinutes : DefaultCatalogTtlMinutes);

    public static RedisCacheSettings FromConfiguration(IConfiguration configuration)
    {
        var enabled = bool.TryParse(configuration["Redis:Enabled"], out var parsedEnabled) && parsedEnabled;
        var instanceName = configuration["Redis:InstanceName"];
        var ttlMinutes = int.TryParse(configuration["Redis:CatalogTtlMinutes"], out var parsedTtlMinutes)
            ? parsedTtlMinutes
            : DefaultCatalogTtlMinutes;

        return new RedisCacheSettings(
            enabled,
            string.IsNullOrWhiteSpace(instanceName) ? DefaultInstanceName : instanceName,
            ttlMinutes);
    }
}
