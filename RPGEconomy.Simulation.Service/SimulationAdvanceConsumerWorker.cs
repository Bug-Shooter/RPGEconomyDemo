using System.Text.Json;
using Confluent.Kafka;
using RPGEconomy.Application.Abstractions.Services;
using RPGEconomy.Application.Messaging;
using RPGEconomy.Infrastructure.Messaging;

namespace RPGEconomy.Simulation.Service;

public sealed class SimulationAdvanceConsumerWorker : BackgroundService
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly KafkaSettings _settings;
    private readonly ILogger<SimulationAdvanceConsumerWorker> _logger;

    public SimulationAdvanceConsumerWorker(
        IServiceScopeFactory scopeFactory,
        KafkaSettings settings,
        ILogger<SimulationAdvanceConsumerWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _settings = settings;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var consumerConfig = new ConsumerConfig
        {
            BootstrapServers = _settings.BootstrapServers,
            GroupId = _settings.ConsumerGroupId,
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false
        };

        using var consumer = new ConsumerBuilder<string, string>(consumerConfig).Build();
        consumer.Subscribe(_settings.AdvanceRequestedTopic);

        _logger.LogInformation(
            "Simulation advance consumer subscribed. Topic={Topic}, GroupId={GroupId}",
            _settings.AdvanceRequestedTopic,
            _settings.ConsumerGroupId);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var consumed = consumer.Consume(stoppingToken);
                var message = JsonSerializer.Deserialize<SimulationAdvanceRequested>(
                    consumed.Message.Value,
                    SerializerOptions);

                if (message is null)
                {
                    _logger.LogWarning("Skipping empty simulation advance message at {TopicPartitionOffset}", consumed.TopicPartitionOffset);
                    consumer.Commit(consumed);
                    continue;
                }

                _logger.LogInformation(
                    "Simulation advance requested. JobId={JobId}, WorldId={WorldId}, Days={Days}, IdempotencyKey={IdempotencyKey}",
                    message.JobId,
                    message.WorldId,
                    message.Days,
                    message.IdempotencyKey);

                using var scope = _scopeFactory.CreateScope();
                var processor = scope.ServiceProvider.GetRequiredService<ISimulationJobProcessor>();
                await processor.ProcessAsync(message, stoppingToken);

                consumer.Commit(consumed);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Failed to deserialize simulation advance message");
            }
            catch (ConsumeException ex)
            {
                _logger.LogError(ex, "Kafka consume failed");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Simulation advance message processing failed");
            }
        }

        consumer.Close();
    }
}
