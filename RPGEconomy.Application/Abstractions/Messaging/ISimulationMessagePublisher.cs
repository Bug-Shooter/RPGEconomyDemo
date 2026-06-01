using RPGEconomy.Application.Messaging;

namespace RPGEconomy.Application.Abstractions.Messaging;

public interface ISimulationMessagePublisher
{
    Task PublishAdvanceRequestedAsync(
        SimulationAdvanceRequested message,
        CancellationToken cancellationToken = default);

    Task PublishAdvanceCompletedAsync(
        SimulationAdvanceCompleted message,
        CancellationToken cancellationToken = default);

    Task PublishAdvanceFailedAsync(
        SimulationAdvanceFailed message,
        CancellationToken cancellationToken = default);

    Task PublishAdvanceCanceledAsync(
        SimulationAdvanceCanceled message,
        CancellationToken cancellationToken = default);
}
