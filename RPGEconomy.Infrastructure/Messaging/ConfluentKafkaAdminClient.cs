using Confluent.Kafka;
using Confluent.Kafka.Admin;

namespace RPGEconomy.Infrastructure.Messaging;

public sealed class ConfluentKafkaAdminClient : IKafkaAdminClient, IDisposable
{
    private readonly IAdminClient _adminClient;

    public ConfluentKafkaAdminClient(KafkaSettings settings)
    {
        _adminClient = new AdminClientBuilder(
            new AdminClientConfig
            {
                BootstrapServers = settings.BootstrapServers
            }).Build();
    }

    public async Task CreateTopicsAsync(
        IReadOnlyCollection<KafkaTopicDefinition> topics,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _adminClient.CreateTopicsAsync(
                topics.Select(topic => new TopicSpecification
                {
                    Name = topic.Name,
                    NumPartitions = topic.Partitions,
                    ReplicationFactor = topic.ReplicationFactor
                }));
        }
        catch (CreateTopicsException ex)
        {
            throw new KafkaTopicCreationException(
                ex.Results
                    .Select(result => new KafkaTopicCreationError(
                        result.Topic,
                        result.Error.Code == ErrorCode.TopicAlreadyExists
                            ? KafkaTopicCreationErrorCode.TopicAlreadyExists
                            : KafkaTopicCreationErrorCode.Other,
                        result.Error.Reason))
                    .ToList()
                    .AsReadOnly(),
                ex);
        }
    }

    public void Dispose() => _adminClient.Dispose();
}
