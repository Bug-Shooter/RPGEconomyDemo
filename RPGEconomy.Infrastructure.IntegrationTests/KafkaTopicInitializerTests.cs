using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using RPGEconomy.Infrastructure.Messaging;

namespace RPGEconomy.Infrastructure.IntegrationTests;

public class KafkaTopicInitializerTests
{
    [Fact]
    public async Task InitializeAsync_Should_Not_Call_Admin_Client_When_Disabled()
    {
        var admin = new FakeKafkaAdminClient();
        var initializer = new KafkaTopicInitializer(
            admin,
            new KafkaSettings { EnsureTopics = false },
            NullLogger<KafkaTopicInitializer>.Instance);

        await initializer.InitializeAsync(TestContext.Current.CancellationToken);

        admin.CreateCalls.Should().Be(0);
    }

    [Fact]
    public async Task InitializeAsync_Should_Create_Configured_Topics()
    {
        var admin = new FakeKafkaAdminClient();
        var settings = new KafkaSettings
        {
            EnsureTopics = true,
            TopicPartitions = 5,
            TopicReplicationFactor = 2,
            AdvanceRequestedTopic = "requested",
            AdvanceCompletedTopic = "completed",
            AdvanceFailedTopic = "failed",
            AdvanceCanceledTopic = "canceled"
        };
        var initializer = new KafkaTopicInitializer(
            admin,
            settings,
            NullLogger<KafkaTopicInitializer>.Instance);

        await initializer.InitializeAsync(TestContext.Current.CancellationToken);

        admin.CreateCalls.Should().Be(1);
        admin.CreatedTopics.Select(topic => topic.Name)
            .Should()
            .BeEquivalentTo(["requested", "completed", "failed", "canceled"]);
        admin.CreatedTopics.Should().OnlyContain(topic =>
            topic.Partitions == 5 &&
            topic.ReplicationFactor == 2);
    }

    [Fact]
    public async Task InitializeAsync_Should_Ignore_TopicAlreadyExists()
    {
        var admin = new FakeKafkaAdminClient
        {
            ExceptionToThrow = new KafkaTopicCreationException(
            [
                new KafkaTopicCreationError("requested", KafkaTopicCreationErrorCode.TopicAlreadyExists, "exists"),
                new KafkaTopicCreationError("completed", KafkaTopicCreationErrorCode.TopicAlreadyExists, "exists")
            ])
        };
        var initializer = new KafkaTopicInitializer(
            admin,
            new KafkaSettings { EnsureTopics = true },
            NullLogger<KafkaTopicInitializer>.Instance);

        var action = async () => await initializer.InitializeAsync(TestContext.Current.CancellationToken);

        await action.Should().NotThrowAsync();
    }

    [Fact]
    public async Task InitializeAsync_Should_Throw_For_Unknown_Admin_Error()
    {
        var admin = new FakeKafkaAdminClient
        {
            ExceptionToThrow = new KafkaTopicCreationException(
            [
                new KafkaTopicCreationError("requested", KafkaTopicCreationErrorCode.Other, "broker unavailable")
            ])
        };
        var initializer = new KafkaTopicInitializer(
            admin,
            new KafkaSettings { EnsureTopics = true },
            NullLogger<KafkaTopicInitializer>.Instance);

        var action = async () => await initializer.InitializeAsync(TestContext.Current.CancellationToken);

        await action.Should().ThrowAsync<KafkaTopicCreationException>();
    }

    private sealed class FakeKafkaAdminClient : IKafkaAdminClient
    {
        public int CreateCalls { get; private set; }
        public IReadOnlyCollection<KafkaTopicDefinition> CreatedTopics { get; private set; } = [];
        public Exception? ExceptionToThrow { get; init; }

        public Task CreateTopicsAsync(
            IReadOnlyCollection<KafkaTopicDefinition> topics,
            CancellationToken cancellationToken = default)
        {
            CreateCalls++;
            CreatedTopics = topics;

            if (ExceptionToThrow is not null)
                throw ExceptionToThrow;

            return Task.CompletedTask;
        }
    }
}
