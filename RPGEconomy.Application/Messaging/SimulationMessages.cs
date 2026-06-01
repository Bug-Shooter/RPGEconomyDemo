namespace RPGEconomy.Application.Messaging;

public record SimulationAdvanceRequested(
    int JobId,
    int WorldId,
    int Days,
    string IdempotencyKey,
    string RequestHash,
    DateTime RequestedAtUtc);

public record SimulationAdvanceCompleted(
    int JobId,
    int WorldId,
    int DaysRequested,
    int DaysCompleted,
    string IdempotencyKey,
    DateTime CompletedAtUtc);

public record SimulationAdvanceFailed(
    int JobId,
    int WorldId,
    int DaysRequested,
    int DaysCompleted,
    string IdempotencyKey,
    string Error,
    DateTime FailedAtUtc);

public record SimulationAdvanceCanceled(
    int JobId,
    int WorldId,
    int DaysRequested,
    int DaysCompleted,
    string IdempotencyKey,
    DateTime CanceledAtUtc);
