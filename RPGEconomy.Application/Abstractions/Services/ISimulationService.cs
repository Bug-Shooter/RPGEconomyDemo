using RPGEconomy.Application.DTOs;
using RPGEconomy.Domain.Common;

namespace RPGEconomy.Application.Abstractions.Services;

public interface ISimulationService
{
    Task<Result<SimulationJobDto>> AdvanceAsync(
        RunSimulationCommand command,
        string idempotencyKey,
        CancellationToken cancellationToken = default);

    Task<Result<SimulationJobDto>> GetJobAsync(
        int worldId,
        int jobId,
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<SimulationJobDto>>> GetJobsAsync(
        int worldId,
        CancellationToken cancellationToken = default);

    Task<Result<SimulationJobDto>> CancelAsync(
        int worldId,
        int jobId,
        bool force = false,
        CancellationToken cancellationToken = default);
}
