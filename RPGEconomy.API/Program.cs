namespace RPGEconomy.API;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.ConfigureApiLogging();
        builder.Services.AddApiHostServices(builder.Configuration);

        var app = builder.Build();
        app.InitializeApiDependencies();
        app.UseApiPipeline();
        app.Run();
    }
}
