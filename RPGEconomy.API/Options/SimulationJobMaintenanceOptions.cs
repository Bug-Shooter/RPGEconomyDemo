namespace RPGEconomy.API.Options;

public sealed class SimulationJobMaintenanceOptions
{
    public bool Enabled { get; init; } = true;
    public int StaleAfterMinutes { get; init; } = 10;
    public int PollIntervalSeconds { get; init; } = 60;
    public int BatchSize { get; init; } = 50;

    public TimeSpan StaleAfter => TimeSpan.FromMinutes(Math.Max(1, StaleAfterMinutes));
    public TimeSpan PollInterval => TimeSpan.FromSeconds(Math.Max(5, PollIntervalSeconds));
    public int EffectiveBatchSize => Math.Max(1, BatchSize);
}
