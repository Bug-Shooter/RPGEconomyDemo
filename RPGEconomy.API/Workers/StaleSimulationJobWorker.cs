using Microsoft.Extensions.Options;
using RPGEconomy.API.Options;
using RPGEconomy.Application.Abstractions.Services;

namespace RPGEconomy.API.Workers;

public sealed class StaleSimulationJobWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IOptions<SimulationJobMaintenanceOptions> _options;
    private readonly ILogger<StaleSimulationJobWorker> _logger;

    public StaleSimulationJobWorker(
        IServiceScopeFactory scopeFactory,
        IOptions<SimulationJobMaintenanceOptions> options,
        ILogger<StaleSimulationJobWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var options = _options.Value;
        if (!options.Enabled)
        {
            _logger.LogInformation("Stale simulation job maintenance is disabled.");
            return;
        }

        await CancelStaleJobsAsync(options, stoppingToken);

        using var timer = new PeriodicTimer(options.PollInterval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
            await CancelStaleJobsAsync(options, stoppingToken);
    }

    private async Task CancelStaleJobsAsync(
        SimulationJobMaintenanceOptions options,
        CancellationToken cancellationToken)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var maintenance = scope.ServiceProvider.GetRequiredService<ISimulationJobMaintenanceService>();
            var canceled = await maintenance.CancelStaleActiveJobsAsync(
                options.StaleAfter,
                options.EffectiveBatchSize,
                cancellationToken);

            if (canceled > 0)
                _logger.LogWarning("Auto-canceled {Count} stale simulation jobs.", canceled);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Stale simulation job maintenance failed.");
        }
    }
}
