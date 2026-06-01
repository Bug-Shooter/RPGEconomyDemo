using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Confluent.Kafka;
using RPGEconomy.Application.Abstractions.Messaging;
using RPGEconomy.Application.Abstractions.Repositories;
using RPGEconomy.Application.Abstractions.Services;
using RPGEconomy.Application.Abstractions.Analytics;
using RPGEconomy.Infrastructure.Analytics;
using RPGEconomy.Infrastructure.Caching;
using RPGEconomy.Infrastructure.Decorators;
using RPGEconomy.Infrastructure.Messaging;
using RPGEconomy.Infrastructure.Persistence;
using RPGEconomy.Infrastructure.Persistence.Repositories;

namespace RPGEconomy.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration? configuration = null)
    {
        services.AddSingleton<IDbConnectionFactory>(serviceProvider =>
        {
            var configuration = serviceProvider.GetRequiredService<IConfiguration>();
            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Connection string not found");

            return new NpgsqlConnectionFactory(connectionString);
        });

        // Repositories - Scrutor scan
        services.Scan(scan => scan
            .FromAssemblyOf<WorldRepository>()
            .AddClasses(c => c.AssignableTo(typeof(IRepository<>)))
            .AsImplementedInterfaces()
            .WithScopedLifetime());

        // Repository interfaces not covered by IRepository<T>
        services.AddScoped<IWarehouseRepository, WarehouseRepository>();
        services.AddScoped<IMarketRepository, MarketRepository>();
        services.AddScoped<ISettlementRepository, SettlementRepository>();
        services.AddScoped<IPopulationGroupRepository, PopulationGroupRepository>();
        services.AddScoped<ISimulationJobRepository, SimulationJobRepository>();
        services.AddScoped<IEconomicEventRepository, EconomicEventRepository>();

        if (configuration is not null)
        {
            services.AddRedisCatalogCache(configuration);
            services.AddKafkaMessaging(configuration);
            services.AddAnalyticsClient(configuration);
        }

        return services;
    }

    private static IServiceCollection AddAnalyticsClient(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var settings = AnalyticsSettings.FromConfiguration(configuration);
        services.AddSingleton(settings);
        services
            .AddGrpcClient<RPGEconomy.Analytics.Grpc.EconomyAnalytics.EconomyAnalyticsClient>(options =>
            {
                options.Address = settings.GrpcEndpoint;
            });
        services.AddScoped<IEconomyAnalyticsClient, GrpcEconomyAnalyticsClient>();

        return services;
    }

    public static IServiceCollection AddKafkaMessaging(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var settings = KafkaSettings.FromConfiguration(configuration);
        services.AddSingleton(settings);
        services.AddSingleton<IKafkaAdminClient, ConfluentKafkaAdminClient>();
        services.AddSingleton<IKafkaTopicInitializer, KafkaTopicInitializer>();
        services.AddSingleton<IProducer<string, string>>(_ =>
            new ProducerBuilder<string, string>(
                new ProducerConfig
                {
                    BootstrapServers = settings.BootstrapServers,
                    Acks = Acks.All,
                    EnableIdempotence = true
                }).Build());
        services.AddSingleton<ISimulationMessagePublisher, KafkaSimulationMessagePublisher>();

        return services;
    }

    public static async Task InitializeKafkaTopicsAsync(
        this IServiceProvider serviceProvider,
        CancellationToken cancellationToken = default)
    {
        var initializer = serviceProvider.GetRequiredService<IKafkaTopicInitializer>();
        await initializer.InitializeAsync(cancellationToken);
    }

    public static IServiceCollection AddSimulationExecutionDecorators(this IServiceCollection services)
    {
        services.Decorate<ISimulationExecutor, LoggingSimulationDecorator>();
        services.Decorate<ISimulationExecutor, TransactionSimulationDecorator>();

        return services;
    }

    private static IServiceCollection AddRedisCatalogCache(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var settings = RedisCacheSettings.FromConfiguration(configuration);
        services.AddSingleton(settings);

        if (!settings.Enabled)
            return services;

        var connectionString = configuration.GetConnectionString("Redis");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("ConnectionStrings:Redis is required when Redis:Enabled is true.");

        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = connectionString;
            options.InstanceName = settings.InstanceName;
        });
        services.AddSingleton<CatalogCache>();

        services.Decorate<IProductTypeService, CachedProductTypeService>();
        services.Decorate<IResourceTypeService, CachedResourceTypeService>();
        services.Decorate<ICurrencyService, CachedCurrencyService>();
        services.Decorate<IRecipeService, CachedRecipeService>();

        return services;
    }
}
