namespace RPGEconomy.Application.Abstractions.Services;

public interface ISimulationJobMaintenanceService
{
    Task<int> CancelStaleActiveJobsAsync(
        TimeSpan staleAfter,
        int batchSize,
        CancellationToken cancellationToken = default);
}
