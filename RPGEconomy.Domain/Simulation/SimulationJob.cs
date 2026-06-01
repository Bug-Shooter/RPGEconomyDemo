using RPGEconomy.Domain.Common;

namespace RPGEconomy.Domain.Simulation;

public class SimulationJob : AggregateRoot
{
    public int WorldId { get; private set; }
    public int Days { get; private set; }
    public string IdempotencyKey { get; private set; }
    public string RequestHash { get; private set; }
    public int DaysCompleted { get; private set; }
    public SimulationJobStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime LastProgressAtUtc { get; private set; }
    public DateTime? StartedAtUtc { get; private set; }
    public DateTime? CompletedAtUtc { get; private set; }
    public string? Error { get; private set; }
    public string? ResultJson { get; private set; }

    public SimulationJob(
        int id,
        int worldId,
        int days,
        string idempotencyKey,
        string requestHash,
        int daysCompleted,
        SimulationJobStatus status,
        DateTime createdAtUtc,
        DateTime? startedAtUtc,
        DateTime? completedAtUtc,
        string? error,
        string? resultJson,
        DateTime? lastProgressAtUtc = null) : base(id)
    {
        WorldId = worldId;
        Days = days;
        IdempotencyKey = idempotencyKey;
        RequestHash = requestHash;
        DaysCompleted = daysCompleted;
        Status = status;
        CreatedAtUtc = createdAtUtc;
        LastProgressAtUtc = lastProgressAtUtc ?? createdAtUtc;
        StartedAtUtc = startedAtUtc;
        CompletedAtUtc = completedAtUtc;
        Error = error;
        ResultJson = resultJson;
    }

    public static SimulationJob Create(int worldId, int days, string idempotencyKey, string requestHash)
        => new(
            0,
            worldId,
            days,
            idempotencyKey,
            requestHash,
            0,
            SimulationJobStatus.Pending,
            DateTime.UtcNow,
            null,
            null,
            null,
            null);

    public Result MarkRunning()
    {
        if (Status != SimulationJobStatus.Pending)
            return Result.Failure("Simulation job has already been started");

        Status = SimulationJobStatus.Running;
        StartedAtUtc = DateTime.UtcNow;
        LastProgressAtUtc = StartedAtUtc.Value;
        Error = null;
        return Result.Success();
    }

    public Result RecordCompletedDay()
    {
        if (Status is not (SimulationJobStatus.Running or SimulationJobStatus.CancelRequested))
            return Result.Failure("Simulation job is not running");

        if (DaysCompleted >= Days)
            return Result.Failure("Simulation job has already processed all days");

        DaysCompleted++;
        LastProgressAtUtc = DateTime.UtcNow;
        return Result.Success();
    }

    public Result RequestCancellation()
    {
        if (Status == SimulationJobStatus.Pending)
            return MarkCanceled();

        if (Status != SimulationJobStatus.Running)
            return Result.Failure("Simulation job cannot be canceled from its current state");

        Status = SimulationJobStatus.CancelRequested;
        LastProgressAtUtc = DateTime.UtcNow;
        return Result.Success();
    }

    public Result MarkCompleted(string resultJson)
    {
        if (Status != SimulationJobStatus.Running)
            return Result.Failure("Simulation job cannot be completed from its current state");

        if (DaysCompleted != Days)
            return Result.Failure("Simulation job cannot be completed before all days are processed");

        Status = SimulationJobStatus.Completed;
        CompletedAtUtc = DateTime.UtcNow;
        LastProgressAtUtc = CompletedAtUtc.Value;
        Error = null;
        ResultJson = resultJson;
        return Result.Success();
    }

    public Result MarkFailed(string error)
    {
        if (Status is not (SimulationJobStatus.Pending or SimulationJobStatus.Running or SimulationJobStatus.CancelRequested))
            return Result.Failure("Simulation job cannot be failed from its current state");

        Status = SimulationJobStatus.Failed;
        CompletedAtUtc = DateTime.UtcNow;
        LastProgressAtUtc = CompletedAtUtc.Value;
        Error = error;
        return Result.Success();
    }

    public Result MarkCanceled(string? resultJson = null, string? reason = null)
    {
        if (Status is not (SimulationJobStatus.Pending or SimulationJobStatus.Running or SimulationJobStatus.CancelRequested))
            return Result.Failure("Simulation job cannot be canceled from its current state");

        Status = SimulationJobStatus.Canceled;
        CompletedAtUtc = DateTime.UtcNow;
        LastProgressAtUtc = CompletedAtUtc.Value;
        Error = reason;
        ResultJson = resultJson;
        return Result.Success();
    }
}
