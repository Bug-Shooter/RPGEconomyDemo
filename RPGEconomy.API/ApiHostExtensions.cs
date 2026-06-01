using Microsoft.OpenApi;
using RPGEconomy.API.Middleware;
using RPGEconomy.API.Options;
using RPGEconomy.API.Workers;
using RPGEconomy.Application;
using RPGEconomy.Identity;
using RPGEconomy.Identity.Migrations;
using RPGEconomy.Infrastructure;
using RPGEconomy.Infrastructure.Migrations;

namespace RPGEconomy.API;

internal static class ApiHostExtensions
{
    public static WebApplicationBuilder ConfigureApiLogging(this WebApplicationBuilder builder)
    {
        builder.Logging.ClearProviders();
        builder.Logging.AddConsole();
        builder.Logging.AddDebug();

        return builder;
    }

    public static IServiceCollection AddApiHostServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddApplication();
        services.AddIdentityAuth(configuration);
        services.AddInfrastructure(configuration);
        services.Configure<SimulationJobMaintenanceOptions>(
            configuration.GetSection("SimulationJobs"));
        services.AddHostedService<StaleSimulationJobWorker>();
        services.AddControllers();
        services.AddEndpointsApiExplorer();
        services.AddConfiguredCors(configuration);
        services.AddConfiguredSwagger();

        return services;
    }

    public static WebApplication InitializeApiDependencies(this WebApplication app)
    {
        app.Configuration.RunDatabaseMigrations();
        app.InitializeIdentityAsync().GetAwaiter().GetResult();
        app.Services.InitializeKafkaTopicsAsync().GetAwaiter().GetResult();

        return app;
    }

    public static WebApplication UseApiPipeline(this WebApplication app)
    {
        app.UseMiddleware<RequestLoggingMiddleware>();
        app.UseMiddleware<ExceptionHandlingMiddleware>();

        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
            app.MapOpenApi();
        }

        app.UseCors("RPGEconomy.UI");
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();

        return app;
    }

    private static IServiceCollection AddConfiguredCors(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddCors(options =>
        {
            var allowedOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

            options.AddPolicy("RPGEconomy.UI", policy =>
            {
                policy.WithOrigins(allowedOrigins)
                    .AllowAnyHeader()
                    .AllowAnyMethod();
            });
        });

        return services;
    }

    private static IServiceCollection AddConfiguredSwagger(this IServiceCollection services)
    {
        services.AddSwaggerGen(options =>
        {
            var bearerScheme = new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Enter JWT bearer token."
            };

            options.AddSecurityDefinition("Bearer", bearerScheme);

            options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecuritySchemeReference("Bearer", document, externalResource: null),
                    []
                }
            });
        });

        return services;
    }
}
