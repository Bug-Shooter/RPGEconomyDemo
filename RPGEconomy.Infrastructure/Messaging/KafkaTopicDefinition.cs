namespace RPGEconomy.Infrastructure.Messaging;

public sealed record KafkaTopicDefinition(
    string Name,
    int Partitions,
    short ReplicationFactor);
