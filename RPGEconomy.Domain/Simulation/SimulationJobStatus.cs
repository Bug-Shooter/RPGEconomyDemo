namespace RPGEconomy.Domain.Simulation;

public enum SimulationJobStatus
{
    Pending = 0,
    Running = 1,
    Completed = 2,
    Failed = 3,
    CancelRequested = 4,
    Canceled = 5
}
