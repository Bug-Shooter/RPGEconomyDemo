using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using RPGEconomy.Application.Abstractions.Messaging;
using RPGEconomy.Application.Abstractions.Repositories;
using RPGEconomy.Application.Abstractions.Services;
using RPGEconomy.Application.DTOs;
using RPGEconomy.Application.Messaging;
using RPGEconomy.Domain.Common;
using RPGEconomy.Domain.Simulation;

namespace RPGEconomy.Application.Services;

public class SimulationService : ISimulationService
{
    public const string IdempotencyConflictPrefix = "IDEMPOTENCY_CONFLICT:";
    public const string ActiveJobConflictPrefix = "ACTIVE_SIMULATION_JOB:";
    public const string NotFoundPrefix = "NOT_FOUND:";

    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private readonly ISimulationJobRepository _simulationJobRepository;
    private readonly IWorldRepository _worldRepository;
    private readonly ISimulationMessagePublisher _publisher;

    public SimulationService(
        ISimulationJobRepository simulationJobRepository,
        IWorldRepository worldRepository,
        ISimulationMessagePublisher publisher)
    {
        _simulationJobRepository = simulationJobRepository;
        _worldRepository = worldRepository;
        _publisher = publisher;
    }

    public async Task<Result<SimulationJobDto>> AdvanceAsync(
        RunSimulationCommand command,
        string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        if (command.WorldId <= 0)
            return Result<SimulationJobDto>.Failure("World id must be greater than zero");

        if (command.Days <= 0)
            return Result<SimulationJobDto>.Failure("Days must be greater than zero");

        idempotencyKey = idempotencyKey.Trim();
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            return Result<SimulationJobDto>.Failure("Idempotency-Key is required");

        var world = await _worldRepository.GetByIdAsync(command.WorldId);
        if (world is null)
            return Result<SimulationJobDto>.Failure($"{NotFoundPrefix}World with id {command.WorldId} was not found");

        var requestHash = ComputeRequestHash(command);
        var existing = await _simulationJobRepository.GetByIdempotencyKeyAsync(idempotencyKey);
        if (existing is not null)
        {
            if (existing.RequestHash != requestHash)
                return Result<SimulationJobDto>.Failure($"{IdempotencyConflictPrefix}Idempotency-Key was already used for a different simulation request");

            return Result<SimulationJobDto>.Success(ToDto(existing));
        }

        var active = await _simulationJobRepository.GetActiveByWorldIdAsync(command.WorldId);
        if (active is not null)
            return Result<SimulationJobDto>.Failure($"{ActiveJobConflictPrefix}{active.Id}");

        var job = SimulationJob.Create(command.WorldId, command.Days, idempotencyKey, requestHash);
        var jobId = await _simulationJobRepository.SaveAsync(job);
        job = await _simulationJobRepository.GetByIdAsync(jobId)
            ?? throw new InvalidOperationException("Created simulation job was not found");

        try
        {
            await _publisher.PublishAdvanceRequestedAsync(
                new SimulationAdvanceRequested(
                    job.Id,
                    job.WorldId,
                    job.Days,
                    job.IdempotencyKey,
                    job.RequestHash,
                    DateTime.UtcNow),
                cancellationToken);
        }
        catch (Exception ex)
        {
            var failResult = job.MarkFailed($"Failed to publish simulation request: {ex.Message}");
            if (failResult.IsSuccess)
                await _simulationJobRepository.SaveAsync(job);

            throw;
        }

        return Result<SimulationJobDto>.Success(ToDto(job));
    }

    public async Task<Result<SimulationJobDto>> GetJobAsync(
        int worldId,
        int jobId,
        CancellationToken cancellationToken = default)
    {
        var job = await _simulationJobRepository.GetByIdAsync(jobId);
        if (job is null || job.WorldId != worldId)
            return Result<SimulationJobDto>.Failure($"{NotFoundPrefix}Simulation job with id {jobId} was not found");

        return Result<SimulationJobDto>.Success(ToDto(job));
    }

    public async Task<Result<IReadOnlyList<SimulationJobDto>>> GetJobsAsync(
        int worldId,
        CancellationToken cancellationToken = default)
    {
        var world = await _worldRepository.GetByIdAsync(worldId);
        if (world is null)
            return Result<IReadOnlyList<SimulationJobDto>>.Failure($"{NotFoundPrefix}World with id {worldId} was not found");

        var jobs = await _simulationJobRepository.GetByWorldIdAsync(worldId);
        return Result<IReadOnlyList<SimulationJobDto>>.Success(jobs.Select(ToDto).ToList().AsReadOnly());
    }

    public async Task<Result<SimulationJobDto>> CancelAsync(
        int worldId,
        int jobId,
        bool force = false,
        CancellationToken cancellationToken = default)
    {
        var job = await _simulationJobRepository.GetByIdAsync(jobId);
        if (job is null || job.WorldId != worldId)
            return Result<SimulationJobDto>.Failure($"{NotFoundPrefix}Simulation job with id {jobId} was not found");

        var cancelResult = force
            ? job.MarkCanceled(reason: "Simulation job was force-canceled by user request.")
            : job.RequestCancellation();

        if (!cancelResult.IsSuccess)
            return Result<SimulationJobDto>.Failure(cancelResult.Error!);

        await _simulationJobRepository.SaveAsync(job);
        return Result<SimulationJobDto>.Success(ToDto(job));
    }

    private static string ComputeRequestHash(RunSimulationCommand command)
    {
        var payload = $"{command.WorldId}:{command.Days}";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexString(hash);
    }

    private static SimulationJobDto ToDto(SimulationJob job)
    {
        var result = string.IsNullOrWhiteSpace(job.ResultJson)
            ? null
            : JsonSerializer.Deserialize<SimulationResultDto>(job.ResultJson, SerializerOptions);

        return new SimulationJobDto(
            job.Id,
            job.WorldId,
            job.Days,
            job.DaysCompleted,
            job.Status,
            job.IdempotencyKey,
            job.CreatedAtUtc,
            job.LastProgressAtUtc,
            job.StartedAtUtc,
            job.CompletedAtUtc,
            job.Error,
            result);
    }
}
