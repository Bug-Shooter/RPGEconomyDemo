namespace RPGEconomy.Infrastructure.Messaging;

public interface IKafkaAdminClient
{
    Task CreateTopicsAsync(
        IReadOnlyCollection<KafkaTopicDefinition> topics,
        CancellationToken cancellationToken = default);
}
