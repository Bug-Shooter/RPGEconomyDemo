using Microsoft.Extensions.Logging;

namespace RPGEconomy.Infrastructure.Messaging;

public sealed class KafkaTopicInitializer : IKafkaTopicInitializer
{
    private readonly IKafkaAdminClient _adminClient;
    private readonly KafkaSettings _settings;
    private readonly ILogger<KafkaTopicInitializer> _logger;

    public KafkaTopicInitializer(
        IKafkaAdminClient adminClient,
        KafkaSettings settings,
        ILogger<KafkaTopicInitializer> logger)
    {
        _adminClient = adminClient;
        _settings = settings;
        _logger = logger;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        if (!_settings.EnsureTopics)
        {
            _logger.LogInformation("Kafka topic initialization is disabled.");
            return;
        }

        var topics = _settings.Topics
            .Distinct(StringComparer.Ordinal)
            .Select(topic => new KafkaTopicDefinition(
                topic,
                _settings.TopicPartitions,
                _settings.TopicReplicationFactor))
            .ToList()
            .AsReadOnly();

        try
        {
            await _adminClient.CreateTopicsAsync(topics, cancellationToken);

            _logger.LogInformation(
                "Kafka topics initialized. Topics={Topics}, Partitions={Partitions}, ReplicationFactor={ReplicationFactor}",
                string.Join(", ", topics.Select(topic => topic.Name)),
                _settings.TopicPartitions,
                _settings.TopicReplicationFactor);
        }
        catch (KafkaTopicCreationException ex) when (ex.Errors.Count > 0 &&
                                                     ex.Errors.All(error => error.Code == KafkaTopicCreationErrorCode.TopicAlreadyExists))
        {
            _logger.LogInformation(
                "Kafka topics already exist. Topics={Topics}",
                string.Join(", ", ex.Errors.Select(error => error.Topic)));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Kafka topic initialization failed.");
            throw;
        }
    }
}
