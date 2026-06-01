using Microsoft.Extensions.Configuration;

namespace RPGEconomy.Infrastructure.Analytics;

public sealed record AnalyticsSettings(Uri GrpcEndpoint)
{
    private static readonly Uri DefaultGrpcEndpoint = new("http://localhost:7005");

    public static AnalyticsSettings FromConfiguration(IConfiguration configuration)
    {
        var endpoint = configuration["Analytics:GrpcEndpoint"];
        if (string.IsNullOrWhiteSpace(endpoint))
            return new AnalyticsSettings(DefaultGrpcEndpoint);

        return new AnalyticsSettings(new Uri(endpoint, UriKind.Absolute));
    }
}
