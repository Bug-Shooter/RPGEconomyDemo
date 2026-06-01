using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using RPGEconomy.API;
using RPGEconomy.Application.Abstractions.Analytics;
using RPGEconomy.Application.Abstractions.Messaging;
using RPGEconomy.Application.DTOs.Analytics;
using RPGEconomy.Application.Messaging;
using RPGEconomy.Domain.Common;
using RPGEconomy.Testing;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace RPGEconomy.API.IntegrationTests;

public class TestApiFactory : WebApplicationFactory<Program>
{
    private readonly Action<IServiceCollection>? _configureServices;

    public TestApiFactory(Action<IServiceCollection>? configureServices = null)
        => _configureServices = configureServices;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var settingsPath = TestConnectionStrings.GetSettingsPath();

        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddJsonFile(settingsPath, optional: false, reloadOnChange: false);
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = TestConnectionStrings.TestDatabase,
                ["ConnectionStrings:IdentityConnection"] = TestConnectionStrings.TestIdentityDatabase,
                ["Jwt:Issuer"] = TestConnectionStrings.JwtSettings.Issuer,
                ["Jwt:Audience"] = TestConnectionStrings.JwtSettings.Audience,
                ["Jwt:SigningKey"] = TestConnectionStrings.JwtSettings.SigningKey,
                ["Jwt:AccessTokenMinutes"] = TestConnectionStrings.JwtSettings.AccessTokenMinutes.ToString(),
                ["IdentityBootstrapUser:Email"] = TestConnectionStrings.BootstrapUserEmail,
                ["IdentityBootstrapUser:Password"] = TestConnectionStrings.BootstrapUserPassword,
                ["Redis:Enabled"] = "false",
                ["Kafka:EnsureTopics"] = "false",
                ["SimulationJobs:Enabled"] = "false"
            });
        });

        if (_configureServices is not null)
        {
            builder.ConfigureServices(_configureServices);
        }

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<ISimulationMessagePublisher>();
            services.AddSingleton<ISimulationMessagePublisher, FakeSimulationMessagePublisher>();
            services.RemoveAll<IEconomyAnalyticsClient>();
            services.AddSingleton<IEconomyAnalyticsClient, FakeEconomyAnalyticsClient>();
        });
    }

    public new HttpClient CreateClient()
    {
        ApplyEnvironmentOverrides();
        return base.CreateClient();
    }

    public async Task<HttpClient> CreateAuthenticatedClientAsync()
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new
            {
                email = TestConnectionStrings.BootstrapUserEmail,
                password = TestConnectionStrings.BootstrapUserPassword
            },
            TestContext.Current.CancellationToken);

        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"Failed to authenticate test client. Status: {response.StatusCode}. Body: {body}");

        var payload = await response.Content.ReadFromJsonAsync<LoginResponse>(cancellationToken: TestContext.Current.CancellationToken)
            ?? throw new InvalidOperationException("Auth response body was empty.");

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", payload.AccessToken);
        return client;
    }

    private sealed record LoginResponse(string AccessToken, string TokenType, DateTime ExpiresAtUtc);

    private sealed class FakeSimulationMessagePublisher : ISimulationMessagePublisher
    {
        public Task PublishAdvanceRequestedAsync(SimulationAdvanceRequested message, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task PublishAdvanceCompletedAsync(SimulationAdvanceCompleted message, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task PublishAdvanceFailedAsync(SimulationAdvanceFailed message, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task PublishAdvanceCanceledAsync(SimulationAdvanceCanceled message, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class FakeEconomyAnalyticsClient : IEconomyAnalyticsClient
    {
        public Task<Result<SettlementAnalyticsReportDto>> AnalyzeSettlementAsync(
            SettlementAnalyticsSnapshotDto snapshot,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Result<SettlementAnalyticsReportDto>.Success(
                new SettlementAnalyticsReportDto(
                    snapshot.SettlementId,
                    [
                        new EconomyRecommendationDto(
                            "Medium",
                            "Shortage",
                            "Test analytics recommendation",
                            snapshot.MarketProducts.Select(product => product.ProductTypeId).Take(1).ToList().AsReadOnly(),
                            null)
                    ])));
    }

    private static void ApplyEnvironmentOverrides()
    {
        Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", TestConnectionStrings.TestDatabase);
        Environment.SetEnvironmentVariable("ConnectionStrings__IdentityConnection", TestConnectionStrings.TestIdentityDatabase);
        Environment.SetEnvironmentVariable("Jwt__Issuer", TestConnectionStrings.JwtSettings.Issuer);
        Environment.SetEnvironmentVariable("Jwt__Audience", TestConnectionStrings.JwtSettings.Audience);
        Environment.SetEnvironmentVariable("Jwt__SigningKey", TestConnectionStrings.JwtSettings.SigningKey);
        Environment.SetEnvironmentVariable("Jwt__AccessTokenMinutes", TestConnectionStrings.JwtSettings.AccessTokenMinutes.ToString());
        Environment.SetEnvironmentVariable("IdentityBootstrapUser__Email", TestConnectionStrings.BootstrapUserEmail);
        Environment.SetEnvironmentVariable("IdentityBootstrapUser__Password", TestConnectionStrings.BootstrapUserPassword);
        Environment.SetEnvironmentVariable("Redis__Enabled", "false");
        Environment.SetEnvironmentVariable("Kafka__EnsureTopics", "false");
        Environment.SetEnvironmentVariable("SimulationJobs__Enabled", "false");
    }
}
