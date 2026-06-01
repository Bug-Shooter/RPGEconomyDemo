using Dapper;
using DbUp;
using Npgsql;

namespace RPGEconomy.Identity.Migrations;

public sealed class MigrationRunner
{
    private readonly string _connectionString;

    public MigrationRunner(string connectionString)
        => _connectionString = connectionString;

    public void Run()
    {
        EnsureDatabaseExists();

        var upgrader = DeployChanges.To
            .PostgresqlDatabase(_connectionString)
            .WithScriptsEmbeddedInAssembly(typeof(MigrationRunner).Assembly)
            .LogToConsole()
            .Build();

        var result = upgrader.PerformUpgrade();

        if (!result.Successful)
            throw new Exception("Identity database migration failed.", result.Error);
    }

    private void EnsureDatabaseExists()
    {
        var masterConnectionString = GetMasterConnectionString();

        using var connection = new NpgsqlConnection(masterConnectionString);
        connection.Open();

        var databaseName = GetDatabaseName();
        var exists = connection.ExecuteScalar<int>(
            "SELECT COUNT(*) FROM pg_database WHERE datname = @DbName",
            new { DbName = databaseName });

        if (exists == 0)
        {
            connection.Execute($"CREATE DATABASE \"{databaseName}\"");
        }
    }

    private string GetMasterConnectionString()
    {
        var builder = new NpgsqlConnectionStringBuilder(_connectionString)
        {
            Database = "postgres"
        };

        return builder.ToString();
    }

    private string GetDatabaseName()
    {
        var builder = new NpgsqlConnectionStringBuilder(_connectionString);
        return builder.Database ?? throw new InvalidOperationException("Database name not specified.");
    }
}
