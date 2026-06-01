using FluentAssertions;
using Dapper;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using RPGEconomy.Application.Abstractions.Services;
using RPGEconomy.Application.DTOs;
using RPGEconomy.Domain.Common;
using RPGEconomy.Domain.Simulation;
using RPGEconomy.Testing;
using System.Net;
using System.Net.Http.Json;

namespace RPGEconomy.API.IntegrationTests;

[Collection(IntegrationTestCollection.Database)]
public class SimulationAndMiddlewareApiTests : IAsyncLifetime
{
    private readonly DatabaseFixture _fixture;
    private readonly TestApiFactory _factory = new();

    public SimulationAndMiddlewareApiTests(DatabaseFixture fixture)
        => _fixture = fixture;

    public ValueTask InitializeAsync() =>
        new(PostgresTestDatabase.ResetAsync());

    public ValueTask DisposeAsync() =>
        new(Task.CompletedTask);

    [Fact]
    public async Task AdvanceSimulation_Should_Return_Accepted_And_Expose_Job_Status()
    {
        var client = await _factory.CreateAuthenticatedClientAsync();
        await using var connection = await PostgresTestDatabase.OpenConnectionAsync();
        var worldId = await new TestDataSeeder(connection).CreateWorldAsync(currentDay: 5);

        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/worlds/{worldId}/simulation/advance");
        request.Headers.Add("Idempotency-Key", "request-1");
        request.Content = JsonContent.Create(new { days = 2 });

        var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        response.Headers.Location.Should().NotBeNull();
        var payload = await response.Content.ReadFromJsonAsync<SimulationJobResponse>(cancellationToken: TestContext.Current.CancellationToken);
        payload.Should().NotBeNull();
        payload!.WorldId.Should().Be(worldId);
        payload.Days.Should().Be(2);
        payload.Status.Should().Be(SimulationJobStatus.Pending);

        var statusResponse = await client.GetAsync(
            $"/api/worlds/{worldId}/simulation/jobs/{payload.Id}",
            TestContext.Current.CancellationToken);
        statusResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var listResponse = await client.GetAsync(
            $"/api/worlds/{worldId}/simulation/jobs",
            TestContext.Current.CancellationToken);
        listResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var jobs = await listResponse.Content.ReadFromJsonAsync<IReadOnlyList<SimulationJobResponse>>(cancellationToken: TestContext.Current.CancellationToken);
        jobs.Should().ContainSingle(x => x.Id == payload.Id);
    }

    [Fact]
    public async Task AdvanceSimulation_Should_Return_Same_Job_For_Duplicate_Idempotency_Key()
    {
        var client = await _factory.CreateAuthenticatedClientAsync();
        await using var connection = await PostgresTestDatabase.OpenConnectionAsync();
        var worldId = await new TestDataSeeder(connection).CreateWorldAsync();

        var first = await PostAdvanceAsync(client, worldId, 2, "request-1");
        var firstPayload = await first.Content.ReadFromJsonAsync<SimulationJobResponse>(cancellationToken: TestContext.Current.CancellationToken);
        var second = await PostAdvanceAsync(client, worldId, 2, "request-1");
        var secondPayload = await second.Content.ReadFromJsonAsync<SimulationJobResponse>(cancellationToken: TestContext.Current.CancellationToken);

        second.StatusCode.Should().Be(HttpStatusCode.Accepted);
        secondPayload!.Id.Should().Be(firstPayload!.Id);
    }

    [Fact]
    public async Task AdvanceSimulation_Should_Return_Conflict_When_World_Has_Active_Job()
    {
        var client = await _factory.CreateAuthenticatedClientAsync();
        await using var connection = await PostgresTestDatabase.OpenConnectionAsync();
        var worldId = await new TestDataSeeder(connection).CreateWorldAsync();

        var first = await PostAdvanceAsync(client, worldId, 2, "request-1");
        var firstPayload = await first.Content.ReadFromJsonAsync<SimulationJobResponse>(cancellationToken: TestContext.Current.CancellationToken);
        var second = await PostAdvanceAsync(client, worldId, 2, "request-2");

        second.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var conflict = await second.Content.ReadFromJsonAsync<ActiveJobConflictResponse>(cancellationToken: TestContext.Current.CancellationToken);
        conflict.Should().NotBeNull();
        conflict!.ActiveJobId.Should().Be(firstPayload!.Id);
    }

    [Fact]
    public async Task CancelSimulation_Should_Cancel_Pending_Job()
    {
        var client = await _factory.CreateAuthenticatedClientAsync();
        await using var connection = await PostgresTestDatabase.OpenConnectionAsync();
        var worldId = await new TestDataSeeder(connection).CreateWorldAsync();
        var advance = await PostAdvanceAsync(client, worldId, 2, "request-1");
        var job = await advance.Content.ReadFromJsonAsync<SimulationJobResponse>(cancellationToken: TestContext.Current.CancellationToken);

        var cancel = await client.PostAsync(
            $"/api/worlds/{worldId}/simulation/jobs/{job!.Id}/cancel",
            null,
            TestContext.Current.CancellationToken);

        cancel.StatusCode.Should().Be(HttpStatusCode.OK);
        var canceled = await cancel.Content.ReadFromJsonAsync<SimulationJobResponse>(cancellationToken: TestContext.Current.CancellationToken);
        canceled.Should().NotBeNull();
        canceled!.Status.Should().Be(SimulationJobStatus.Canceled);
    }

    [Fact]
    public async Task CancelSimulation_Should_Force_Cancel_Running_Job()
    {
        var client = await _factory.CreateAuthenticatedClientAsync();
        await using var connection = await PostgresTestDatabase.OpenConnectionAsync();
        var worldId = await new TestDataSeeder(connection).CreateWorldAsync();
        var advance = await PostAdvanceAsync(client, worldId, 2, "request-1");
        var job = await advance.Content.ReadFromJsonAsync<SimulationJobResponse>(cancellationToken: TestContext.Current.CancellationToken);
        await connection.ExecuteAsync(
            "UPDATE simulation_jobs SET status = 1, started_at_utc = now(), last_progress_at_utc = now() WHERE id = @Id",
            new { job!.Id });

        var cancel = await client.PostAsync(
            $"/api/worlds/{worldId}/simulation/jobs/{job.Id}/cancel?force=true",
            null,
            TestContext.Current.CancellationToken);

        cancel.StatusCode.Should().Be(HttpStatusCode.OK);
        var canceled = await cancel.Content.ReadFromJsonAsync<SimulationJobResponse>(cancellationToken: TestContext.Current.CancellationToken);
        canceled.Should().NotBeNull();
        canceled!.Status.Should().Be(SimulationJobStatus.Canceled);
        canceled.Error.Should().Contain("force-canceled");
    }

    [Fact]
    public async Task AdvanceSimulation_Should_Require_Idempotency_Key()
    {
        var client = await _factory.CreateAuthenticatedClientAsync();
        await using var connection = await PostgresTestDatabase.OpenConnectionAsync();
        var worldId = await new TestDataSeeder(connection).CreateWorldAsync();

        var response = await client.PostAsJsonAsync(
            $"/api/worlds/{worldId}/simulation/advance",
            new { days = 2 },
            cancellationToken: TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ExceptionMiddleware_Should_Return_500_Json()
    {
        await PostgresTestDatabase.ResetAsync();
        using var factory = new TestApiFactory(services =>
        {
            services.RemoveAll<IWorldService>();
            services.AddScoped<IWorldService, ThrowingWorldService>();
        });
        var client = await factory.CreateAuthenticatedClientAsync();

        var response = await client.GetAsync("/api/worlds", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
        var payload = await response.Content.ReadFromJsonAsync<ErrorResponse>(cancellationToken: TestContext.Current.CancellationToken);
        payload.Should().NotBeNull();
        payload!.Error.Should().Be("Internal server error");
        payload.Message.Should().Be("boom");
    }

    private static Task<HttpResponseMessage> PostAdvanceAsync(
        HttpClient client,
        int worldId,
        int days,
        string idempotencyKey)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/worlds/{worldId}/simulation/advance");
        request.Headers.Add("Idempotency-Key", idempotencyKey);
        request.Content = JsonContent.Create(new { days });
        return client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    private sealed record SimulationJobResponse(
        int Id,
        int WorldId,
        int Days,
        int DaysCompleted,
        SimulationJobStatus Status,
        string IdempotencyKey,
        DateTime CreatedAtUtc,
        DateTime LastProgressAtUtc,
        DateTime? StartedAtUtc,
        DateTime? CompletedAtUtc,
        string? Error,
        object? Result);

    private sealed record ActiveJobConflictResponse(int ActiveJobId);
    private sealed record ErrorResponse(string Error, string Message);

    private sealed class ThrowingWorldService : IWorldService
    {
        public Task<Result<WorldDto>> CreateAsync(string name, string description) => throw new InvalidOperationException("boom");
        public Task<Result<WorldDto>> GetByIdAsync(int id) => throw new InvalidOperationException("boom");
        public Task<Result<IReadOnlyList<WorldDto>>> GetAllAsync() => throw new InvalidOperationException("boom");
        public Task<Result<WorldDto>> UpdateAsync(int id, string name, string description) => throw new InvalidOperationException("boom");
        public Task<Result> DeleteAsync(int id) => throw new InvalidOperationException("boom");
    }
}
