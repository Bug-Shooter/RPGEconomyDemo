using System.Text.Json;
using System.Transactions;
using RPGEconomy.Application.Abstractions.Messaging;
using RPGEconomy.Application.Abstractions.Repositories;
using RPGEconomy.Application.Abstractions.Services;
using RPGEconomy.Application.DTOs;
using RPGEconomy.Application.Messaging;
using RPGEconomy.Domain.Common;
using RPGEconomy.Domain.Simulation;

namespace RPGEconomy.Application.Services;

public sealed class SimulationJobProcessor : ISimulationJobProcessor
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private readonly ISimulationJobRepository _jobRepository;
    private readonly ISimulationExecutor _simulationExecutor;
    private readonly ISimulationMessagePublisher _publisher;

    public SimulationJobProcessor(
        ISimulationJobRepository jobRepository,
        ISimulationExecutor simulationExecutor,
        ISimulationMessagePublisher publisher)
    {
        _jobRepository = jobRepository;
        _simulationExecutor = simulationExecutor;
        _publisher = publisher;
    }

    public async Task ProcessAsync(
        SimulationAdvanceRequested message,
        CancellationToken cancellationToken = default)
    {
        var job = await _jobRepository.GetByIdAsync(message.JobId);
        if (job is null || job.IdempotencyKey != message.IdempotencyKey || job.RequestHash != message.RequestHash)
        {
            await _publisher.PublishAdvanceFailedAsync(
                new SimulationAdvanceFailed(
                    message.JobId,
                    message.WorldId,
                    message.Days,
                    0,
                    message.IdempotencyKey,
                    "Simulation job was not found or did not match the request",
                    DateTime.UtcNow),
                cancellationToken);
            return;
        }

        try
        {
            await ProcessJobAsync(message, job, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            if (await TryFailActiveJobAsync(job.Id, $"Simulation job processing failed: {ex.Message}", cancellationToken))
                return;

            throw;
        }
    }

    private async Task ProcessJobAsync(
        SimulationAdvanceRequested message,
        SimulationJob job,
        CancellationToken cancellationToken)
    {
        if (await PublishExistingOutcomeAsync(job, cancellationToken))
            return;

        if (!await EnsureJobStartedAsync(job, cancellationToken))
            return;

        if (job.Status == SimulationJobStatus.CancelRequested)
        {
            await CancelAsync(job, cancellationToken);
            return;
        }

        SimulationResultDto? firstResult = null;
        SimulationResultDto? lastResult = null;

        while (job.DaysCompleted < job.Days)
        {
            cancellationToken.ThrowIfCancellationRequested();

            job = await _jobRepository.GetByIdAsync(job.Id)
                ?? throw new InvalidOperationException($"Simulation job {message.JobId} disappeared while processing");

            if (job.Status == SimulationJobStatus.CancelRequested)
            {
                await CancelAsync(job, cancellationToken, firstResult, lastResult);
                return;
            }

            if (job.Status != SimulationJobStatus.Running)
            {
                await PublishExistingOutcomeAsync(job, cancellationToken);
                return;
            }

            var dayResult = await ExecuteAndRecordDayAsync(job, cancellationToken);
            if (!dayResult.IsSuccess)
            {
                if (!await TryFailActiveJobAsync(job.Id, dayResult.Error!, cancellationToken))
                {
                    var latestJob = await _jobRepository.GetByIdAsync(job.Id);
                    if (latestJob is not null)
                        await PublishExistingOutcomeAsync(latestJob, cancellationToken);
                }

                return;
            }

            job = await _jobRepository.GetByIdAsync(job.Id)
                ?? throw new InvalidOperationException($"Simulation job {message.JobId} disappeared while processing");

            firstResult ??= dayResult.Value!;
            lastResult = dayResult.Value!;
        }

        if (job.Status == SimulationJobStatus.CancelRequested)
        {
            await CancelAsync(job, cancellationToken, firstResult, lastResult);
            return;
        }

        await CompleteAsync(job, firstResult, lastResult, cancellationToken);
    }

    private async Task<bool> EnsureJobStartedAsync(
        SimulationJob job,
        CancellationToken cancellationToken)
    {
        if (job.Status != SimulationJobStatus.Pending)
            return true;

        var startResult = job.MarkRunning();
        if (!startResult.IsSuccess)
        {
            await FailAsync(job, startResult.Error!, cancellationToken);
            return false;
        }

        await _jobRepository.SaveAsync(job);
        return true;
    }

    private async Task<bool> TryFailActiveJobAsync(
        int jobId,
        string error,
        CancellationToken cancellationToken)
    {
        var latestJob = await _jobRepository.GetByIdAsync(jobId);
        if (latestJob?.Status is not (SimulationJobStatus.Pending or SimulationJobStatus.Running or SimulationJobStatus.CancelRequested))
            return false;

        await FailAsync(latestJob, error, cancellationToken);
        return true;
    }

    private async Task<Result<SimulationResultDto>> ExecuteAndRecordDayAsync(
        SimulationJob job,
        CancellationToken cancellationToken)
    {
        using var scope = new TransactionScope(
            TransactionScopeOption.Required,
            new TransactionOptions { IsolationLevel = IsolationLevel.ReadCommitted },
            TransactionScopeAsyncFlowOption.Enabled);

        var executionResult = await _simulationExecutor.ExecuteAsync(
            new SimulationExecutionRequest(job.Id, job.WorldId, 1),
            cancellationToken);

        if (!executionResult.IsSuccess)
            return Result<SimulationResultDto>.Failure(executionResult.Error!);

        var latestJob = await _jobRepository.GetByIdAsync(job.Id)
            ?? throw new InvalidOperationException($"Simulation job {job.Id} disappeared while recording progress");

        var progressResult = latestJob.RecordCompletedDay();
        if (!progressResult.IsSuccess)
            return Result<SimulationResultDto>.Failure(progressResult.Error!);

        await _jobRepository.SaveAsync(latestJob);
        scope.Complete();

        return Result<SimulationResultDto>.Success(executionResult.Value!.Result);
    }

    private async Task FailAsync(
        SimulationJob job,
        string error,
        CancellationToken cancellationToken)
    {
        var fail = job.MarkFailed(error);
        if (fail.IsSuccess)
            await _jobRepository.SaveAsync(job);

        await _publisher.PublishAdvanceFailedAsync(
            new SimulationAdvanceFailed(
                job.Id,
                job.WorldId,
                job.Days,
                job.DaysCompleted,
                job.IdempotencyKey,
                error,
                DateTime.UtcNow),
            cancellationToken);
    }

    private async Task CompleteAsync(
        SimulationJob job,
        SimulationResultDto? firstResult,
        SimulationResultDto? lastResult,
        CancellationToken cancellationToken)
    {
        var completedResult = BuildFinalResult(job.WorldId, firstResult, lastResult);
        var complete = job.MarkCompleted(JsonSerializer.Serialize(completedResult, SerializerOptions));
        if (!complete.IsSuccess)
        {
            await FailAsync(job, complete.Error!, cancellationToken);
            return;
        }

        await _jobRepository.SaveAsync(job);
        await _publisher.PublishAdvanceCompletedAsync(
            new SimulationAdvanceCompleted(
                job.Id,
                job.WorldId,
                job.Days,
                job.DaysCompleted,
                job.IdempotencyKey,
                DateTime.UtcNow),
            cancellationToken);
    }

    private async Task CancelAsync(
        SimulationJob job,
        CancellationToken cancellationToken,
        SimulationResultDto? firstResult = null,
        SimulationResultDto? lastResult = null)
    {
        var resultJson = lastResult is null
            ? null
            : JsonSerializer.Serialize(BuildFinalResult(job.WorldId, firstResult, lastResult), SerializerOptions);

        var cancel = job.MarkCanceled(resultJson);
        if (cancel.IsSuccess)
            await _jobRepository.SaveAsync(job);

        await _publisher.PublishAdvanceCanceledAsync(
            new SimulationAdvanceCanceled(
                job.Id,
                job.WorldId,
                job.Days,
                job.DaysCompleted,
                job.IdempotencyKey,
                DateTime.UtcNow),
            cancellationToken);
    }

    private async Task<bool> PublishExistingOutcomeAsync(
        SimulationJob job,
        CancellationToken cancellationToken)
    {
        switch (job.Status)
        {
            case SimulationJobStatus.Completed:
                await _publisher.PublishAdvanceCompletedAsync(
                    new SimulationAdvanceCompleted(job.Id, job.WorldId, job.Days, job.DaysCompleted, job.IdempotencyKey, DateTime.UtcNow),
                    cancellationToken);
                return true;
            case SimulationJobStatus.Failed:
                await _publisher.PublishAdvanceFailedAsync(
                    new SimulationAdvanceFailed(job.Id, job.WorldId, job.Days, job.DaysCompleted, job.IdempotencyKey, job.Error ?? "Simulation failed", DateTime.UtcNow),
                    cancellationToken);
                return true;
            case SimulationJobStatus.Canceled:
                await _publisher.PublishAdvanceCanceledAsync(
                    new SimulationAdvanceCanceled(job.Id, job.WorldId, job.Days, job.DaysCompleted, job.IdempotencyKey, DateTime.UtcNow),
                    cancellationToken);
                return true;
            default:
                return false;
        }
    }

    private static SimulationResultDto BuildFinalResult(
        int worldId,
        SimulationResultDto? firstResult,
        SimulationResultDto? lastResult)
    {
        if (lastResult is null)
            return new SimulationResultDto(worldId, 0, 0, []);

        return new SimulationResultDto(
            worldId,
            firstResult?.DaysBefore ?? lastResult.DaysBefore,
            lastResult.DaysAfter,
            lastResult.Settlements);
    }
}
