using FluentAssertions;
using RPGEconomy.Application.Abstractions.Messaging;
using RPGEconomy.Application.Abstractions.Repositories;
using RPGEconomy.Application.DTOs;
using RPGEconomy.Application.Messaging;
using RPGEconomy.Application.Services;
using RPGEconomy.Domain.Simulation;
using WorldEntity = RPGEconomy.Domain.World.World;

namespace RPGEconomy.Application.Tests;

public class SimulationServiceTests
{
    [Fact]
    public async Task AdvanceAsync_Should_Create_Pending_Job_And_Publish_Request()
    {
        var worlds = new WorldRepositoryFake(new WorldEntity(1, "World", "Desc", 0));
        var jobs = new SimulationJobRepositoryFake();
        var publisher = new FakeSimulationMessagePublisher();
        var service = new SimulationService(jobs, worlds, publisher);

        var result = await service.AdvanceAsync(new RunSimulationCommand(1, 2), "request-1", TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Status.Should().Be(SimulationJobStatus.Pending);
        result.Value.Days.Should().Be(2);
        publisher.AdvanceRequested.Should().ContainSingle(x => x.JobId == result.Value.Id && x.WorldId == 1 && x.Days == 2);
    }

    [Fact]
    public async Task AdvanceAsync_Should_Return_Existing_Job_For_Same_Idempotency_Key_And_Payload()
    {
        var worlds = new WorldRepositoryFake(new WorldEntity(1, "World", "Desc", 0));
        var jobs = new SimulationJobRepositoryFake();
        var publisher = new FakeSimulationMessagePublisher();
        var service = new SimulationService(jobs, worlds, publisher);

        var first = await service.AdvanceAsync(new RunSimulationCommand(1, 2), "request-1", TestContext.Current.CancellationToken);
        var second = await service.AdvanceAsync(new RunSimulationCommand(1, 2), "request-1", TestContext.Current.CancellationToken);

        first.IsSuccess.Should().BeTrue();
        second.IsSuccess.Should().BeTrue();
        second.Value!.Id.Should().Be(first.Value!.Id);
        publisher.AdvanceRequested.Should().ContainSingle();
    }

    [Fact]
    public async Task AdvanceAsync_Should_Reject_Same_Idempotency_Key_With_Different_Payload()
    {
        var worlds = new WorldRepositoryFake(new WorldEntity(1, "World", "Desc", 0));
        var jobs = new SimulationJobRepositoryFake();
        var service = new SimulationService(jobs, worlds, new FakeSimulationMessagePublisher());

        await service.AdvanceAsync(new RunSimulationCommand(1, 2), "request-1", TestContext.Current.CancellationToken);
        var second = await service.AdvanceAsync(new RunSimulationCommand(1, 3), "request-1", TestContext.Current.CancellationToken);

        second.IsSuccess.Should().BeFalse();
        second.Error.Should().StartWith(SimulationService.IdempotencyConflictPrefix);
    }

    [Fact]
    public async Task AdvanceAsync_Should_Reject_New_Job_When_World_Has_Active_Job()
    {
        var worlds = new WorldRepositoryFake(new WorldEntity(1, "World", "Desc", 0));
        var jobs = new SimulationJobRepositoryFake();
        var service = new SimulationService(jobs, worlds, new FakeSimulationMessagePublisher());

        await service.AdvanceAsync(new RunSimulationCommand(1, 2), "request-1", TestContext.Current.CancellationToken);
        var second = await service.AdvanceAsync(new RunSimulationCommand(1, 2), "request-2", TestContext.Current.CancellationToken);

        second.IsSuccess.Should().BeFalse();
        second.Error.Should().StartWith(SimulationService.ActiveJobConflictPrefix);
    }

    [Fact]
    public async Task CancelAsync_Should_Cancel_Pending_Job()
    {
        var worlds = new WorldRepositoryFake(new WorldEntity(1, "World", "Desc", 0));
        var jobs = new SimulationJobRepositoryFake();
        var service = new SimulationService(jobs, worlds, new FakeSimulationMessagePublisher());
        var created = await service.AdvanceAsync(new RunSimulationCommand(1, 2), "request-1", TestContext.Current.CancellationToken);

        var canceled = await service.CancelAsync(1, created.Value!.Id, cancellationToken: TestContext.Current.CancellationToken);

        canceled.IsSuccess.Should().BeTrue();
        canceled.Value!.Status.Should().Be(SimulationJobStatus.Canceled);
    }

    [Fact]
    public async Task GetJobsAsync_Should_Return_World_Jobs_Newest_First()
    {
        var worlds = new WorldRepositoryFake(new WorldEntity(1, "World", "Desc", 0));
        var jobs = new SimulationJobRepositoryFake();
        var service = new SimulationService(jobs, worlds, new FakeSimulationMessagePublisher());

        var first = await service.AdvanceAsync(new RunSimulationCommand(1, 2), "request-1", TestContext.Current.CancellationToken);
        var firstJob = (await jobs.GetByIdAsync(first.Value!.Id))!;
        firstJob.MarkCanceled();
        await jobs.SaveAsync(firstJob);
        var second = await service.AdvanceAsync(new RunSimulationCommand(1, 1), "request-2", TestContext.Current.CancellationToken);

        var result = await service.GetJobsAsync(1, TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Select(x => x.Id).Should().Equal(second.Value!.Id, first.Value.Id);
    }

    [Fact]
    public async Task CancelAsync_Should_Force_Cancel_Running_Job_When_Requested()
    {
        var worlds = new WorldRepositoryFake(new WorldEntity(1, "World", "Desc", 0));
        var jobs = new SimulationJobRepositoryFake();
        var service = new SimulationService(jobs, worlds, new FakeSimulationMessagePublisher());
        var created = await service.AdvanceAsync(new RunSimulationCommand(1, 2), "request-1", TestContext.Current.CancellationToken);
        var job = (await jobs.GetByIdAsync(created.Value!.Id))!;
        job.MarkRunning();
        await jobs.SaveAsync(job);

        var canceled = await service.CancelAsync(1, job.Id, force: true, cancellationToken: TestContext.Current.CancellationToken);

        canceled.IsSuccess.Should().BeTrue();
        canceled.Value!.Status.Should().Be(SimulationJobStatus.Canceled);
        canceled.Value.Error.Should().Contain("force-canceled");
        (await jobs.GetActiveByWorldIdAsync(1)).Should().BeNull();
    }

    [Fact]
    public async Task Maintenance_Should_Cancel_Stale_Active_Jobs()
    {
        var jobs = new SimulationJobRepositoryFake();
        var staleCreatedAt = DateTime.UtcNow.AddMinutes(-20);
        var staleJob = new SimulationJob(
            0,
            1,
            2,
            "request-1",
            "hash-1",
            0,
            SimulationJobStatus.Running,
            staleCreatedAt,
            staleCreatedAt,
            null,
            null,
            null,
            staleCreatedAt);
        var jobId = await jobs.SaveAsync(staleJob);
        var maintenance = new SimulationJobMaintenanceService(jobs);

        var canceled = await maintenance.CancelStaleActiveJobsAsync(TimeSpan.FromMinutes(10), 50, TestContext.Current.CancellationToken);

        canceled.Should().Be(1);
        var job = await jobs.GetByIdAsync(jobId);
        job!.Status.Should().Be(SimulationJobStatus.Canceled);
        job.Error.Should().Contain("auto-canceled");
        (await jobs.GetActiveByWorldIdAsync(1)).Should().BeNull();
    }

    private sealed class WorldRepositoryFake : IWorldRepository
    {
        private readonly WorldEntity? _world;

        public WorldRepositoryFake(WorldEntity? world = null)
            => _world = world;

        public Task<WorldEntity?> GetByIdAsync(int id) => Task.FromResult(_world?.Id == id ? _world : null);

        public Task<IReadOnlyList<WorldEntity>> GetAllAsync() =>
            Task.FromResult((IReadOnlyList<WorldEntity>)(_world is null ? [] : [_world]));

        public Task<int> SaveAsync(WorldEntity entity) => Task.FromResult(entity.Id);

        public Task DeleteAsync(int id) => Task.CompletedTask;
    }

    private sealed class FakeSimulationMessagePublisher : ISimulationMessagePublisher
    {
        public List<SimulationAdvanceRequested> AdvanceRequested { get; } = [];

        public Task PublishAdvanceRequestedAsync(SimulationAdvanceRequested message, CancellationToken cancellationToken = default)
        {
            AdvanceRequested.Add(message);
            return Task.CompletedTask;
        }

        public Task PublishAdvanceCompletedAsync(SimulationAdvanceCompleted message, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task PublishAdvanceFailedAsync(SimulationAdvanceFailed message, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task PublishAdvanceCanceledAsync(SimulationAdvanceCanceled message, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class SimulationJobRepositoryFake : ISimulationJobRepository
    {
        public Dictionary<int, SimulationJob> Stored { get; } = [];
        private int _nextId = 1;

        public Task<SimulationJob?> GetByIdAsync(int id) => Task.FromResult(Stored.GetValueOrDefault(id));

        public Task<SimulationJob?> GetByIdempotencyKeyAsync(string idempotencyKey) =>
            Task.FromResult(Stored.Values.FirstOrDefault(x => x.IdempotencyKey == idempotencyKey));

        public Task<SimulationJob?> GetActiveByWorldIdAsync(int worldId) =>
            Task.FromResult(Stored.Values.FirstOrDefault(x =>
                x.WorldId == worldId &&
                x.Status is SimulationJobStatus.Pending or SimulationJobStatus.Running or SimulationJobStatus.CancelRequested));

        public Task<IReadOnlyList<SimulationJob>> GetByWorldIdAsync(int worldId, int limit = 25) =>
            Task.FromResult((IReadOnlyList<SimulationJob>)Stored.Values
                .Where(x => x.WorldId == worldId)
                .OrderByDescending(x => x.CreatedAtUtc)
                .Take(limit)
                .Select(x => Clone(x, x.Id))
                .ToList()
                .AsReadOnly());

        public Task<IReadOnlyList<SimulationJob>> GetStaleActiveAsync(DateTime staleBeforeUtc, int limit = 50) =>
            Task.FromResult((IReadOnlyList<SimulationJob>)Stored.Values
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
            Stored[id] = Clone(entity, id);
            return Task.FromResult(id);
        }

        public Task DeleteAsync(int id)
        {
            Stored.Remove(id);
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
