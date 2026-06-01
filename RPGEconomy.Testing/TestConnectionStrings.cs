using Npgsql;
using RPGEconomy.Identity;
using System.Text.Json;

namespace RPGEconomy.Testing;

public static class TestConnectionStrings
{
    private static readonly Lazy<JsonDocument> SettingsDocument = new(LoadSettingsDocument);
    private static readonly Lazy<string> DefaultConnectionString = new(() => LoadConnectionString("DefaultConnection"));
    private static readonly Lazy<string> IdentityConnectionString = new(() => LoadConnectionString("IdentityConnection"));
    private static readonly Lazy<string> BootstrapEmailValue = new(() => LoadRequiredString(IdentityBootstrapUserOptions.SectionName, "Email"));
    private static readonly Lazy<string> BootstrapPasswordValue = new(() => LoadRequiredString(IdentityBootstrapUserOptions.SectionName, "Password"));
    private static readonly Lazy<JwtOptions> JwtSettingsValue = new(LoadJwtSettings);

    public static string TestDatabase => DefaultConnectionString.Value;
    public static string TestIdentityDatabase => IdentityConnectionString.Value;
    public static string BootstrapUserEmail => BootstrapEmailValue.Value;
    public static string BootstrapUserPassword => BootstrapPasswordValue.Value;
    public static JwtOptions JwtSettings => JwtSettingsValue.Value;

    public static string DatabaseName
    {
        get
        {
            var builder = new NpgsqlConnectionStringBuilder(TestDatabase);
            return builder.Database ?? throw new InvalidOperationException("Database name not specified");
        }
    }

    public static string IdentityDatabaseName
    {
        get
        {
            var builder = new NpgsqlConnectionStringBuilder(TestIdentityDatabase);
            return builder.Database ?? throw new InvalidOperationException("Identity database name not specified");
        }
    }

    public static string AdminDatabase
    {
        get
        {
            return GetAdminDatabase(TestDatabase);
        }
    }

    public static string IdentityAdminDatabase => GetAdminDatabase(TestIdentityDatabase);

    public static string GetSettingsPath()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);

        while (current is not null)
        {
            var candidate = Path.Combine(current.FullName, "appsettings.Test.json");
            if (File.Exists(candidate))
                return candidate;

            var repoCandidate = Path.Combine(current.FullName, "RPGEconomy.Testing", "appsettings.Test.json");
            if (File.Exists(repoCandidate))
                return repoCandidate;

            current = current.Parent;
        }

        throw new FileNotFoundException("Could not locate appsettings.Test.json for test configuration.");
    }

    private static JsonDocument LoadSettingsDocument()
    {
        return JsonDocument.Parse(File.ReadAllText(GetSettingsPath()));
    }

    private static string LoadConnectionString(string name)
    {
        var document = SettingsDocument.Value;

        if (document.RootElement.TryGetProperty("ConnectionStrings", out var connectionStrings) &&
            connectionStrings.TryGetProperty(name, out var connection) &&
            !string.IsNullOrWhiteSpace(connection.GetString()))
        {
            return connection.GetString()!;
        }

        throw new InvalidOperationException($"ConnectionStrings:{name} is missing in appsettings.Test.json.");
    }

    private static string LoadRequiredString(string sectionName, string key)
    {
        var document = SettingsDocument.Value;
        if (document.RootElement.TryGetProperty(sectionName, out var section) &&
            section.TryGetProperty(key, out var value) &&
            !string.IsNullOrWhiteSpace(value.GetString()))
        {
            return value.GetString()!;
        }

        throw new InvalidOperationException($"{sectionName}:{key} is missing in appsettings.Test.json.");
    }

    private static JwtOptions LoadJwtSettings()
    {
        var document = SettingsDocument.Value;
        if (!document.RootElement.TryGetProperty(JwtOptions.SectionName, out var section))
            throw new InvalidOperationException("Jwt section is missing in appsettings.Test.json.");

        var options = new JwtOptions
        {
            Issuer = section.GetProperty("Issuer").GetString() ?? string.Empty,
            Audience = section.GetProperty("Audience").GetString() ?? string.Empty,
            SigningKey = section.GetProperty("SigningKey").GetString() ?? string.Empty,
            AccessTokenMinutes = section.GetProperty("AccessTokenMinutes").GetInt32()
        };

        options.Validate();
        return options;
    }

    private static string GetAdminDatabase(string connectionString)
    {
        var builder = new NpgsqlConnectionStringBuilder(connectionString)
        {
            Database = "postgres"
        };

        return builder.ConnectionString;
    }
}
