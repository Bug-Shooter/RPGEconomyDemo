using Microsoft.Extensions.Configuration;

namespace RPGEconomy.Infrastructure.Messaging;

public sealed class KafkaSettings
{
    public string BootstrapServers { get; init; } = "localhost:9092";
    public string ConsumerGroupId { get; init; } = "rpgeconomy-simulation-service";
    public bool EnsureTopics { get; init; } = true;
    public int TopicPartitions { get; init; } = 3;
    public short TopicReplicationFactor { get; init; } = 1;
    public string AdvanceRequestedTopic { get; init; } = "rpgeconomy.simulation.advance.requested";
    public string AdvanceCompletedTopic { get; init; } = "rpgeconomy.simulation.advance.completed";
    public string AdvanceFailedTopic { get; init; } = "rpgeconomy.simulation.advance.failed";
    public string AdvanceCanceledTopic { get; init; } = "rpgeconomy.simulation.advance.canceled";

    public IReadOnlyList<string> Topics =>
    [
        AdvanceRequestedTopic,
        AdvanceCompletedTopic,
        AdvanceFailedTopic,
        AdvanceCanceledTopic
    ];

    public static KafkaSettings FromConfiguration(IConfiguration configuration)
    {
        var section = configuration.GetSection("Kafka");
        var defaults = new KafkaSettings();

        return new KafkaSettings
        {
            BootstrapServers = section[nameof(BootstrapServers)] ?? defaults.BootstrapServers,
            ConsumerGroupId = section[nameof(ConsumerGroupId)] ?? defaults.ConsumerGroupId,
            EnsureTopics = ReadBool(section, nameof(EnsureTopics), defaults.EnsureTopics),
            TopicPartitions = ReadInt(section, nameof(TopicPartitions), defaults.TopicPartitions),
            TopicReplicationFactor = ReadShort(section, nameof(TopicReplicationFactor), defaults.TopicReplicationFactor),
            AdvanceRequestedTopic = section[nameof(AdvanceRequestedTopic)] ?? defaults.AdvanceRequestedTopic,
            AdvanceCompletedTopic = section[nameof(AdvanceCompletedTopic)] ?? defaults.AdvanceCompletedTopic,
            AdvanceFailedTopic = section[nameof(AdvanceFailedTopic)] ?? defaults.AdvanceFailedTopic,
            AdvanceCanceledTopic = section[nameof(AdvanceCanceledTopic)] ?? defaults.AdvanceCanceledTopic
        };
    }

    private static bool ReadBool(IConfiguration section, string key, bool defaultValue) =>
        bool.TryParse(section[key], out var value) ? value : defaultValue;

    private static int ReadInt(IConfiguration section, string key, int defaultValue) =>
        int.TryParse(section[key], out var value) ? value : defaultValue;

    private static short ReadShort(IConfiguration section, string key, short defaultValue) =>
        short.TryParse(section[key], out var value) ? value : defaultValue;
}
