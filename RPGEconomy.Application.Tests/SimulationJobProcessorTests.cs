using FluentAssertions;
using RPGEconomy.Application.Abstractions.Messaging;
using RPGEconomy.Application.Abstractions.Repositories;
using RPGEconomy.Application.Abstractions.Services;
using RPGEconomy.Application.DTOs;
using RPGEconomy.Application.Messaging;
using RPGEconomy.Application.Services;
using RPGEconomy.Domain.Common;
using RPGEconomy.Domain.Simulation;

namespace RPGEconomy.Application.Tests;

public class SimulationJobProcessorTests
{
    [Fact]
    public async Task ProcessAsync_Should_Advance_Days_Complete_Job_And_Publish_Outcome()
    {
        var jobs = new SimulationJobRepositoryFake();
        var jobId = await jobs.SaveAsync(SimulationJob.Create(1, 2, "request-1", "hash-1"));
        var executor = new FakeSimulationExecutor();
        var publisher = new FakeSimulationMessagePublisher();
        var processor = new SimulationJobProcessor(jobs, executor, publisher);

        await processor.ProcessAsync(new SimulationAdvanceRequested(jobId, 1, 2, "request-1", "hash-1", DateTime.UtcNow), TestContext.Current.CancellationToken);

        var job = await jobs.GetByIdAsync(jobId);
        job!.Status.Should().Be(SimulationJobStatus.Completed);
        job.DaysCompleted.Should().Be(2);
        job.ResultJson.Should().NotBeNullOrWhiteSpace();
        executor.Calls.Should().Be(2);
        publisher.Completed.Should().ContainSingle(x => x.JobId == jobId && x.DaysCompleted == 2);
    }

    [Fact]
    public async Task ProcessAsync_Should_Not_Reexecute_Completed_Duplicate()
    {
        var jobs = new SimulationJobRepositoryFake();
        var job = SimulationJob.Create(1, 1, "request-1", "hash-1");
        var jobId = await jobs.SaveAsync(job);
        job = (await jobs.GetByIdAsync(jobId))!;
        job.MarkRunning();
        job.RecordCompletedDay();
        job.MarkCompleted("{}");
        await jobs.SaveAsync(job);
        var executor = new FakeSimulationExecutor();
        var publisher = new FakeSimulationMessagePublisher();
        var processor = new SimulationJobProcessor(jobs, executor, publisher);

        await processor.ProcessAsync(new SimulationAdvanceRequested(jobId, 1, 1, "request-1", "hash-1", DateTime.UtcNow), TestContext.Current.CancellationToken);

        executor.Calls.Should().Be(0);
        publisher.Completed.Should().ContainSingle(x => x.JobId == jobId);
    }

    [Fact]
    public async Task ProcessAsync_Should_Cancel_Job_That_Was_Canceled_Before_Start()
    {
        var jobs = new SimulationJobRepositoryFake();
        var jobId = await jobs.SaveAsync(SimulationJob.Create(1, 2, "request-1", "hash-1"));
        var job = (await jobs.GetByIdAsync(jobId))!;
        job.RequestCancellation();
        await jobs.SaveAsync(job);
        var executor = new FakeSimulationExecutor();
        var publisher = new FakeSimulationMessagePublisher();
        var processor = new SimulationJobProcessor(jobs, executor, publisher);

        await processor.ProcessAsync(new SimulationAdvanceRequested(jobId, 1, 2, "request-1", "hash-1", DateTime.UtcNow), TestContext.Current.CancellationToken);

        executor.Calls.Should().Be(0);
        publisher.Canceled.Should().ContainSingle(x => x.JobId == jobId);
    }

    [Fact]
    public async Task ProcessAsync_Should_Stop_When_Cancellation_Is_Requested_Between_Days()
    {
        var jobs = new SimulationJobRepositoryFake();
        var jobId = await jobs.SaveAsync(SimulationJob.Create(1, 3, "request-1", "hash-1"));
        jobs.CancelAfterFirstCompletedDay = true;
        var executor = new FakeSimulationExecutor();
        var publisher = new FakeSimulationMessagePublisher();
        var processor = new SimulationJobProcessor(jobs, executor, publisher);

        await processor.ProcessAsync(new SimulationAdvanceRequested(jobId, 1, 3, "request-1", "hash-1", DateTime.UtcNow), TestContext.Current.CancellationToken);

        var job = await jobs.GetByIdAsync(jobId);
        job!.Status.Should().Be(SimulationJobStatus.Canceled);
        job.DaysCompleted.Should().Be(1);
        executor.Calls.Should().Be(1);
        publisher.Canceled.Should().ContainSingle(x => x.JobId == jobId && x.DaysCompleted == 1);
    }

    [Fact]
    public async Task ProcessAsync_Should_Fail_Active_Job_When_Executor_Throws()
    {
        var jobs = new SimulationJobRepositoryFake();
        var jobId = await jobs.SaveAsync(SimulationJob.Create(1, 2, "request-1", "hash-1"));
        var executor = new FakeSimulationExecutor(() => Task.FromException(new InvalidOperationException("boom")));
        var publisher = new FakeSimulationMessagePublisher();
        var processor = new SimulationJobProcessor(jobs, executor, publisher);

        await processor.ProcessAsync(new SimulationAdvanceRequested(jobId, 1, 2, "request-1", "hash-1", DateTime.UtcNow), TestContext.Current.CancellationToken);

        var job = await jobs.GetByIdAsync(jobId);
        job!.Status.Should().Be(SimulationJobStatus.Failed);
        job.DaysCompleted.Should().Be(0);
        job.Error.Should().Contain("boom");
        (await jobs.GetActiveByWorldIdAsync(1)).Should().BeNull();
        publisher.Failed.Should().ContainSingle(x => x.JobId == jobId && x.DaysCompleted == 0 && x.Error.Contains("boom"));
    }

    private sealed class FakeSimulationExecutor : ISimulationExecutor
    {
        private readonly Func<Task>? _onAfterCall;

        public FakeSimulationExecutor(Func<Task>? onAfterCall = null)
            => _onAfterCall = onAfterCall;

        public int Calls { get; private set; }

        public async Task<Result<SimulationExecutionResult>> ExecuteAsync(
            SimulationExecutionRequest request,
            CancellationToken cancellationToken = default)
        {
            var before = Calls;
            Calls++;
            var result = new SimulationResultDto(request.WorldId, before, before + 1, []);

            if (_onAfterCall is not null)
                await _onAfterCall();

            return Result<SimulationExecutionResult>.Success(new SimulationExecutionResult(result));
        }
    }

    private sealed class FakeSimulationMessagePublisher : ISimulationMessagePublisher
    {
        public List<SimulationAdvanceCompleted> Completed { get; } = [];
        public List<SimulationAdvanceFailed> Failed { get; } = [];
        public List<SimulationAdvanceCanceled> Canceled { get; } = [];

        public Task PublishAdvanceRequestedAsync(SimulationAdvanceRequested message, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task PublishAdvanceCompletedAsync(SimulationAdvanceCompleted message, CancellationToken cancellationToken = default)
        {
            Completed.Add(message);
            return Task.CompletedTask;
        }

        public Task PublishAdvanceFailedAsync(SimulationAdvanceFailed message, CancellationToken cancellationToken = default)
        {
            Failed.Add(message);
            return Task.CompletedTask;
        }

        public Task PublishAdvanceCanceledAsync(SimulationAdvanceCanceled message, CancellationToken cancellationToken = default)
        {
            Canceled.Add(message);
            return Task.CompletedTask;
        }
    }

    private sealed class SimulationJobRepositoryFake : ISimulationJobRepository
    {
        private readonly Dictionary<int, SimulationJob> _stored = [];
        private int _nextId = 1;

        public bool CancelAfterFirstCompletedDay { get; set; }

        public Task<SimulationJob?> GetByIdAsync(int id) => Task.FromResult(_stored.GetValueOrDefault(id));

        public Task<SimulationJob?> GetByIdempotencyKeyAsync(string idempotencyKey) =>
            Task.FromResult(_stored.Values.FirstOrDefault(x => x.IdempotencyKey == idempotencyKey));

        public Task<SimulationJob?> GetActiveByWorldIdAsync(int worldId) =>
            Task.FromResult(_stored.Values.FirstOrDefault(x =>
                x.WorldId == worldId &&
                x.Status is SimulationJobStatus.Pending or SimulationJobStatus.Running or SimulationJobStatus.CancelRequested));

        public Task<IReadOnlyList<SimulationJob>> GetByWorldIdAsync(int worldId, int limit = 25) =>
            Task.FromResult((IReadOnlyList<SimulationJob>)_stored.Values
                .Where(x => x.WorldId == worldId)
                .OrderByDescending(x => x.CreatedAtUtc)
                .Take(limit)
                .Select(x => Clone(x, x.Id))
                .ToList()
                .AsReadOnly());

        public Task<IReadOnlyList<SimulationJob>> GetStaleActiveAsync(DateTime staleBeforeUtc, int limit = 50) =>
            Task.FromResult((IReadOnlyList<SimulationJob>)_stored.Values
                .Where(x =>
                    x.Status is SimulationJobStatus.Pending or SimulationJobStatus.Running or SimulationJobStatus.CancelRequested &&
                    x.LastProgressAtUtc <= staleBeforeUtc)
                .OrderBy(x => x.LastProgressAtUtc)
                .Take(limit)
                .Select(x => Clone(x, x.Id))
                .ToList()
                .AsReadOnly());

        public Task<int> SaveAsync(SimulationJob entity)
        {
            var id = entity.Id == 0 ? _nextId++ : entity.Id;
            _stored[id] = Clone(entity, id);
            if (CancelAfterFirstCompletedDay &&
                _stored[id].DaysCompleted == 1 &&
                _stored[id].Status == SimulationJobStatus.Running)
            {
                _stored[id].RequestCancellation();
            }

            return Task.FromResult(id);
        }

        public Task DeleteAsync(int id)
        {
            _stored.Remove(id);
            return Task.CompletedTask;
        }

        private static SimulationJob Clone(SimulationJob entity, int id) =>
            new(
                id,
                entity.WorldId,
                entity.Days,
                entity.IdempotencyKey,
                entity.RequestHash,
                entity.DaysCompleted,
                entity.Status,
                entity.CreatedAtUtc,
                entity.StartedAtUtc,
                entity.CompletedAtUtc,
                entity.Error,
                entity.ResultJson,
                entity.LastProgressAtUtc);
    }
}
