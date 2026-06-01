using Dapper;
using Npgsql;
using IdentityMigrationRunner = RPGEconomy.Identity.Migrations.MigrationRunner;
using RPGEconomy.Infrastructure.Migrations;

namespace RPGEconomy.Testing;

public sealed class PostgresTestDatabase
{
    private static readonly string[] DomainTablesToTruncate =
    [
        "economic_effects",
        "economic_events",
        "building_input_reserves",
        "population_group_stocks",
        "population_group_consumption",
        "population_groups",
        "inventory_items",
        "market_offers",
        "buildings",
        "warehouses",
        "markets",
        "recipe_ingredients",
        "production_recipes",
        "simulation_jobs",
        "settlements",
        "product_types",
        "resource_types",
        "currencies",
        "worlds"
    ];

    private static readonly string[] IdentityTablesToTruncate =
    [
        "users"
    ];

    public static string ConnectionString => TestConnectionStrings.TestDatabase;
    public static string IdentityConnectionString => TestConnectionStrings.TestIdentityDatabase;

    public static async Task InitializeAsync()
    {
        await EnsureDatabaseExistsAsync(TestConnectionStrings.DatabaseName, TestConnectionStrings.AdminDatabase);
        await EnsureDatabaseExistsAsync(TestConnectionStrings.IdentityDatabaseName, TestConnectionStrings.IdentityAdminDatabase);
        new MigrationRunner(ConnectionString).Run();
        new IdentityMigrationRunner(IdentityConnectionString).Run();
        await ResetAsync();
    }

    public static async Task ResetAsync()
    {
        await ResetDatabaseAsync(ConnectionString, DomainTablesToTruncate);
        await ResetDatabaseAsync(IdentityConnectionString, IdentityTablesToTruncate);
    }

    public static async Task<NpgsqlConnection> OpenConnectionAsync()
    {
        var conn = new NpgsqlConnection(ConnectionString);
        await conn.OpenAsync();
        return conn;
    }

    public static async Task<NpgsqlConnection> OpenIdentityConnectionAsync()
    {
        var conn = new NpgsqlConnection(IdentityConnectionString);
        await conn.OpenAsync();
        return conn;
    }

    private static async Task ResetDatabaseAsync(string connectionString, IReadOnlyList<string> tables)
    {
        await using var conn = new NpgsqlConnection(connectionString);
        await conn.OpenAsync();

        var truncateSql = $"TRUNCATE TABLE {string.Join(", ", tables)} RESTART IDENTITY CASCADE;";
        await conn.ExecuteAsync(truncateSql);
    }

    private static async Task EnsureDatabaseExistsAsync(string databaseName, string adminConnectionString)
    {
        await using var conn = new NpgsqlConnection(adminConnectionString);
        await conn.OpenAsync();

        var exists = await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM pg_database WHERE datname = @databaseName",
            new { databaseName });

        if (exists == 0)
        {
            var command = $"CREATE DATABASE {databaseName}";
            await using var create = new NpgsqlCommand(command, conn);
            await create.ExecuteNonQueryAsync();
        }
    }
}
