using RPGEconomy.Application.Messaging;

namespace RPGEconomy.Application.Abstractions.Services;

public interface ISimulationJobProcessor
{
    Task ProcessAsync(
        SimulationAdvanceRequested message,
        CancellationToken cancellationToken = default);
}
