using RPGEconomy.Application;
using RPGEconomy.Application.Abstractions.Services;
using RPGEconomy.Application.Services;
using RPGEconomy.Infrastructure;
using RPGEconomy.Infrastructure.Migrations;
using RPGEconomy.Simulation;
using RPGEconomy.Simulation.Service;

var builder = Host.CreateApplicationBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddSimulation();
builder.Services.AddSimulationExecutionDecorators();
builder.Services.AddScoped<ISimulationJobProcessor, SimulationJobProcessor>();
builder.Services.AddHostedService<SimulationAdvanceConsumerWorker>();

var host = builder.Build();

host.Services.GetRequiredService<IConfiguration>().RunDatabaseMigrations();
host.Services.InitializeKafkaTopicsAsync().GetAwaiter().GetResult();

host.Run();
