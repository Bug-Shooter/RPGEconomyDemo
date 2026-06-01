using RPGEconomy.Domain.Simulation;

namespace RPGEconomy.Application.Abstractions.Repositories;

public interface ISimulationJobRepository : IRepository<SimulationJob>
{
    Task<SimulationJob?> GetByIdempotencyKeyAsync(string idempotencyKey);
    Task<SimulationJob?> GetActiveByWorldIdAsync(int worldId);
    Task<IReadOnlyList<SimulationJob>> GetByWorldIdAsync(int worldId, int limit = 25);
    Task<IReadOnlyList<SimulationJob>> GetStaleActiveAsync(DateTime staleBeforeUtc, int limit = 50);
}
