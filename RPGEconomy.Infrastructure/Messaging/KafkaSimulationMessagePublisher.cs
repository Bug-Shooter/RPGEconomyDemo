using System.Text.Json;
using Confluent.Kafka;
using RPGEconomy.Application.Abstractions.Messaging;
using RPGEconomy.Application.Messaging;

namespace RPGEconomy.Infrastructure.Messaging;

public sealed class KafkaSimulationMessagePublisher : ISimulationMessagePublisher
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private readonly IProducer<string, string> _producer;
    private readonly KafkaSettings _settings;

    public KafkaSimulationMessagePublisher(
        IProducer<string, string> producer,
        KafkaSettings settings)
    {
        _producer = producer;
        _settings = settings;
    }

    public Task PublishAdvanceRequestedAsync(
        SimulationAdvanceRequested message,
        CancellationToken cancellationToken = default) =>
        PublishAsync(_settings.AdvanceRequestedTopic, message.WorldId.ToString(), message, cancellationToken);

    public Task PublishAdvanceCompletedAsync(
        SimulationAdvanceCompleted message,
        CancellationToken cancellationToken = default) =>
        PublishAsync(_settings.AdvanceCompletedTopic, message.WorldId.ToString(), message, cancellationToken);

    public Task PublishAdvanceFailedAsync(
        SimulationAdvanceFailed message,
        CancellationToken cancellationToken = default) =>
        PublishAsync(_settings.AdvanceFailedTopic, message.WorldId.ToString(), message, cancellationToken);

    public Task PublishAdvanceCanceledAsync(
        SimulationAdvanceCanceled message,
        CancellationToken cancellationToken = default) =>
        PublishAsync(_settings.AdvanceCanceledTopic, message.WorldId.ToString(), message, cancellationToken);

    private Task PublishAsync<T>(
        string topic,
        string key,
        T value,
        CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Serialize(value, SerializerOptions);
        return _producer.ProduceAsync(
            topic,
            new Message<string, string>
            {
                Key = key,
                Value = payload
            },
            cancellationToken);
    }
}
