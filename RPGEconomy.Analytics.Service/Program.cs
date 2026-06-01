using RPGEconomy.Analytics.Services;
using RPGEconomy.Analytics.Service.Interceptors;
using RPGEconomy.Analytics.Service.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddGrpc(options =>
{
    options.Interceptors.Add<GrpcRequestLoggingInterceptor>();
});
builder.Services.AddSingleton<EconomyAnalyticsAdvisor>();

var app = builder.Build();

app.MapGrpcService<EconomyAnalyticsGrpcService>();
app.MapGet("/", () => "RPGEconomy Analytics gRPC service");

app.Run();
