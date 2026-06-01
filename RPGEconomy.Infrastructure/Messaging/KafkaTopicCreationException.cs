namespace RPGEconomy.Infrastructure.Messaging;

public sealed class KafkaTopicCreationException : Exception
{
    public IReadOnlyList<KafkaTopicCreationError> Errors { get; }

    public KafkaTopicCreationException(
        IReadOnlyList<KafkaTopicCreationError> errors,
        Exception? innerException = null)
        : base(BuildMessage(errors), innerException)
    {
        Errors = errors;
    }

    private static string BuildMessage(IReadOnlyList<KafkaTopicCreationError> errors) =>
        errors.Count == 0
            ? "Kafka topic creation failed."
            : $"Kafka topic creation failed: {string.Join("; ", errors.Select(error => $"{error.Topic}: {error.Reason}"))}";
}
