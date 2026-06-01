using RPGEconomy.Application.Abstractions.Repositories;
using RPGEconomy.Application.Abstractions.Services;

namespace RPGEconomy.Application.Services;

public sealed class SimulationJobMaintenanceService : ISimulationJobMaintenanceService
{
    private readonly ISimulationJobRepository _jobRepository;

    public SimulationJobMaintenanceService(ISimulationJobRepository jobRepository)
        => _jobRepository = jobRepository;

    public async Task<int> CancelStaleActiveJobsAsync(
        TimeSpan staleAfter,
        int batchSize,
        CancellationToken cancellationToken = default)
    {
        if (staleAfter <= TimeSpan.Zero || batchSize <= 0)
            return 0;

        var staleBeforeUtc = DateTime.UtcNow.Subtract(staleAfter);
        var jobs = await _jobRepository.GetStaleActiveAsync(staleBeforeUtc, batchSize);
        var canceled = 0;

        foreach (var job in jobs)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var result = job.MarkCanceled(
                reason: $"Simulation job was auto-canceled after {staleAfter.TotalMinutes:0.#} minutes without progress.");

            if (!result.IsSuccess)
                continue;

            await _jobRepository.SaveAsync(job);
            canceled++;
        }

        return canceled;
    }
}
