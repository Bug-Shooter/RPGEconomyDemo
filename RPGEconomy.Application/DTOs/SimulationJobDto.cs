using RPGEconomy.Domain.Simulation;

namespace RPGEconomy.Application.DTOs;

public record SimulationJobDto(
    int Id,
    int WorldId,
    int Days,
    int DaysCompleted,
    SimulationJobStatus Status,
    string IdempotencyKey,
    DateTime CreatedAtUtc,
    DateTime LastProgressAtUtc,
    DateTime? StartedAtUtc,
    DateTime? CompletedAtUtc,
    string? Error,
    SimulationResultDto? Result);
