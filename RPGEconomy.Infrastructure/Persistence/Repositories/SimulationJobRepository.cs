using Dapper;
using RPGEconomy.Application.Abstractions.Repositories;
using RPGEconomy.Domain.Simulation;
using RPGEconomy.Infrastructure.Persistence.Queries;

namespace RPGEconomy.Infrastructure.Persistence.Repositories;

public class SimulationJobRepository : ISimulationJobRepository
{
    private readonly IDbConnectionFactory _factory;

    public SimulationJobRepository(IDbConnectionFactory factory)
        => _factory = factory;

    public async Task<SimulationJob?> GetByIdAsync(int id)
    {
        using var conn = _factory.Create();
        return await conn.QueryFirstOrDefaultAsync<SimulationJob>(
            SimulationJobQueries.GetById,
            new { Id = id });
    }

    public async Task<SimulationJob?> GetByIdempotencyKeyAsync(string idempotencyKey)
    {
        using var conn = _factory.Create();
        return await conn.QueryFirstOrDefaultAsync<SimulationJob>(
            SimulationJobQueries.GetByIdempotencyKey,
            new { IdempotencyKey = idempotencyKey });
    }

    public async Task<SimulationJob?> GetActiveByWorldIdAsync(int worldId)
    {
        using var conn = _factory.Create();
        return await conn.QueryFirstOrDefaultAsync<SimulationJob>(
            SimulationJobQueries.GetActiveByWorldId,
            new { WorldId = worldId });
    }

    public async Task<IReadOnlyList<SimulationJob>> GetByWorldIdAsync(int worldId, int limit = 25)
    {
        using var conn = _factory.Create();
        var jobs = await conn.QueryAsync<SimulationJob>(
            SimulationJobQueries.GetByWorldId,
            new { WorldId = worldId, Limit = limit });
        return jobs.ToList().AsReadOnly();
    }

    public async Task<IReadOnlyList<SimulationJob>> GetStaleActiveAsync(DateTime staleBeforeUtc, int limit = 50)
    {
        using var conn = _factory.Create();
        var jobs = await conn.QueryAsync<SimulationJob>(
            SimulationJobQueries.GetStaleActive,
            new { StaleBeforeUtc = staleBeforeUtc, Limit = limit });
        return jobs.ToList().AsReadOnly();
    }

    public async Task<int> SaveAsync(SimulationJob job)
    {
        using var conn = _factory.Create();

        if (job.IsNew)
        {
            return await conn.ExecuteScalarAsync<int>(SimulationJobQueries.Insert, new
            {
                job.WorldId,
                job.Days,
                job.IdempotencyKey,
                job.RequestHash,
                job.DaysCompleted,
                Status = (int)job.Status,
                job.CreatedAtUtc,
                job.LastProgressAtUtc,
                job.StartedAtUtc,
                job.CompletedAtUtc,
                job.Error,
                job.ResultJson
            });
        }

        await conn.ExecuteAsync(SimulationJobQueries.Update, new
        {
            job.Id,
            job.WorldId,
            job.Days,
            job.IdempotencyKey,
            job.RequestHash,
            job.DaysCompleted,
            Status = (int)job.Status,
            job.CreatedAtUtc,
            job.LastProgressAtUtc,
            job.StartedAtUtc,
            job.CompletedAtUtc,
            job.Error,
            job.ResultJson
        });

        return job.Id;
    }

    public async Task DeleteAsync(int id)
    {
        using var conn = _factory.Create();
        await conn.ExecuteAsync(SimulationJobQueries.Delete, new { Id = id });
    }
}
