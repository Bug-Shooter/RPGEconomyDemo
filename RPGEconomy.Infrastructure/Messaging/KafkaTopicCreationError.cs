namespace RPGEconomy.Infrastructure.Messaging;

public enum KafkaTopicCreationErrorCode
{
    TopicAlreadyExists,
    Other
}

public sealed record KafkaTopicCreationError(
    string Topic,
    KafkaTopicCreationErrorCode Code,
    string Reason);
