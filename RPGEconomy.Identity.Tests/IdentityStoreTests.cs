using Dapper;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using RPGEconomy.Testing;

namespace RPGEconomy.Identity.Tests;

[Collection(IntegrationTestCollection.Database)]
public class IdentityStoreTests : IAsyncLifetime
{
    private readonly DatabaseFixture _fixture;

    public IdentityStoreTests(DatabaseFixture fixture)
        => _fixture = fixture;

    public ValueTask InitializeAsync() =>
        new(PostgresTestDatabase.ResetAsync());

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task UserStore_Should_Create_And_Find_User_By_Normalized_Email_And_Name()
    {
        using var provider = IdentityServiceCollectionFactory.BuildServiceProvider();
        var store = provider.GetRequiredService<IUserStore<ApplicationUser>>();
        var emailStore = Assert.IsAssignableFrom<IUserEmailStore<ApplicationUser>>(store);
        var passwordStore = Assert.IsAssignableFrom<IUserPasswordStore<ApplicationUser>>(store);

        var user = new ApplicationUser
        {
            UserName = "admin@test.local",
            NormalizedUserName = "ADMIN@TEST.LOCAL",
            Email = "admin@test.local",
            NormalizedEmail = "ADMIN@TEST.LOCAL",
            EmailConfirmed = true,
            IsActive = true
        };

        await passwordStore.SetPasswordHashAsync(user, "hash", TestContext.Current.CancellationToken);
        var result = await store.CreateAsync(user, TestContext.Current.CancellationToken);

        result.Succeeded.Should().BeTrue();
        user.Id.Should().BeGreaterThan(0);

        var byName = await store.FindByNameAsync("ADMIN@TEST.LOCAL", TestContext.Current.CancellationToken);
        var byEmail = await emailStore.FindByEmailAsync("ADMIN@TEST.LOCAL", TestContext.Current.CancellationToken);

        byName.Should().NotBeNull();
        byEmail.Should().NotBeNull();
        byName!.Email.Should().Be("admin@test.local");
        byEmail!.Id.Should().Be(user.Id);
    }

    [Fact]
    public async Task UserStore_Should_Enforce_Unique_Normalized_Email_And_UserName()
    {
        using var provider = IdentityServiceCollectionFactory.BuildServiceProvider();
        var store = provider.GetRequiredService<IUserStore<ApplicationUser>>();
        var passwordStore = Assert.IsAssignableFrom<IUserPasswordStore<ApplicationUser>>(store);

        var first = new ApplicationUser
        {
            UserName = "admin@test.local",
            NormalizedUserName = "ADMIN@TEST.LOCAL",
            Email = "admin@test.local",
            NormalizedEmail = "ADMIN@TEST.LOCAL",
            EmailConfirmed = true,
            IsActive = true
        };

        await passwordStore.SetPasswordHashAsync(first, "hash-1", TestContext.Current.CancellationToken);
        await store.CreateAsync(first, TestContext.Current.CancellationToken);

        var second = new ApplicationUser
        {
            UserName = "admin@test.local",
            NormalizedUserName = "ADMIN@TEST.LOCAL",
            Email = "admin@test.local",
            NormalizedEmail = "ADMIN@TEST.LOCAL",
            EmailConfirmed = true,
            IsActive = true
        };

        await passwordStore.SetPasswordHashAsync(second, "hash-2", TestContext.Current.CancellationToken);

        var act = async () => await store.CreateAsync(second, TestContext.Current.CancellationToken);
        await act.Should().ThrowAsync<PostgresException>();
    }

    [Fact]
    public async Task BootstrapSeeder_Should_Create_User_Only_Once()
    {
        using var provider = IdentityServiceCollectionFactory.BuildServiceProvider();
        var seeder = provider.GetRequiredService<BootstrapUserSeeder>();

        await seeder.SeedAsync(TestContext.Current.CancellationToken);
        await seeder.SeedAsync(TestContext.Current.CancellationToken);

        await using var connection = await PostgresTestDatabase.OpenIdentityConnectionAsync();
        var count = await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM users WHERE normalized_email = @Email",
            new { Email = TestConnectionStrings.BootstrapUserEmail.ToUpperInvariant() });

        count.Should().Be(1);
    }
}
