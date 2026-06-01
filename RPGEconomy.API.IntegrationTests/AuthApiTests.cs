using FluentAssertions;
using RPGEconomy.Testing;
using System.Net;
using System.Net.Http.Json;

namespace RPGEconomy.API.IntegrationTests;

[Collection(IntegrationTestCollection.Database)]
public class AuthApiTests : IAsyncLifetime
{
    private readonly TestApiFactory _factory = new();

    public ValueTask InitializeAsync() => new(PostgresTestDatabase.ResetAsync());
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Protected_Endpoint_Should_Return_Unauthorized_For_Anonymous_Request()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/worlds", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_Should_Return_Bearer_Token_For_Bootstrap_User()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new
            {
                email = TestConnectionStrings.BootstrapUserEmail,
                password = TestConnectionStrings.BootstrapUserPassword
            },
            TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var payload = await response.Content.ReadFromJsonAsync<AuthTokenResponse>(cancellationToken: TestContext.Current.CancellationToken);
        payload.Should().NotBeNull();
        payload!.AccessToken.Should().NotBeNullOrWhiteSpace();
        payload.TokenType.Should().Be("Bearer");
    }

    [Fact]
    public async Task Login_Should_Return_Unauthorized_For_Invalid_Credentials()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new
            {
                email = TestConnectionStrings.BootstrapUserEmail,
                password = "wrong-password"
            },
            TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Protected_Endpoint_Should_Return_Ok_For_Authorized_Request()
    {
        var client = await _factory.CreateAuthenticatedClientAsync();

        var response = await client.GetAsync("/api/worlds", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private sealed record AuthTokenResponse(string AccessToken, string TokenType, DateTime ExpiresAtUtc);
}
