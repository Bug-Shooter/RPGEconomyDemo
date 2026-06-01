using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using RPGEconomy.Testing;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace RPGEconomy.Identity.Tests;

[Collection(IntegrationTestCollection.Database)]
public class AuthServiceTests : IAsyncLifetime
{
    private readonly DatabaseFixture _fixture;

    public AuthServiceTests(DatabaseFixture fixture)
        => _fixture = fixture;

    public async ValueTask InitializeAsync()
    {
        await PostgresTestDatabase.ResetAsync();
        using var provider = IdentityServiceCollectionFactory.BuildServiceProvider();
        var seeder = provider.GetRequiredService<BootstrapUserSeeder>();
        await seeder.SeedAsync(TestContext.Current.CancellationToken);
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Login_Should_Return_Jwt_For_Valid_Credentials()
    {
        using var provider = IdentityServiceCollectionFactory.BuildServiceProvider();
        var service = provider.GetRequiredService<IAuthService>();

        var token = await service.LoginAsync(
            TestConnectionStrings.BootstrapUserEmail,
            TestConnectionStrings.BootstrapUserPassword,
            TestContext.Current.CancellationToken);

        token.Should().NotBeNull();
        token!.TokenType.Should().Be("Bearer");

        var jwtSettings = TestConnectionStrings.JwtSettings;
        var handler = new JwtSecurityTokenHandler();
        var principal = handler.ValidateToken(
            token.AccessToken,
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = jwtSettings.Issuer,
                ValidateAudience = true,
                ValidAudience = jwtSettings.Audience,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SigningKey)),
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            },
            out _);

        (principal.FindFirstValue(ClaimTypes.Email) ?? principal.FindFirstValue(JwtRegisteredClaimNames.Email))
            .Should().Be(TestConnectionStrings.BootstrapUserEmail);
    }

    [Fact]
    public async Task Login_Should_Return_Null_For_Invalid_Credentials()
    {
        using var provider = IdentityServiceCollectionFactory.BuildServiceProvider();
        var service = provider.GetRequiredService<IAuthService>();

        var token = await service.LoginAsync(
            TestConnectionStrings.BootstrapUserEmail,
            "wrong-password",
            TestContext.Current.CancellationToken);

        token.Should().BeNull();
    }
}
