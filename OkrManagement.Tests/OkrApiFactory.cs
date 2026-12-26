using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace OkrManagement.Tests;

/// <summary>
/// Boots the API against a throwaway database, one per fixture, so tests see
/// exactly the seeded data and never touch the developer's database.
/// Program applies migrations and seeds on startup, so nothing else is needed.
///
/// SQLite by default. Set OKR_TEST_POSTGRES to a PostgreSQL connection string
/// (any database name; each fixture creates and drops its own) to run the same
/// tests against PostgreSQL, as CI does.
/// </summary>
public class OkrApiFactory : WebApplicationFactory<Program>
{
    private const string PostgresVariable = "OKR_TEST_POSTGRES";

    /// <summary>
    /// The password the seeded accounts get in tests. Random per run: no account
    /// password is written anywhere in the repository.
    /// </summary>
    public static readonly string SeedPassword = $"seed-{Guid.NewGuid():N}";

    static OkrApiFactory()
    {
        // Starting a host blocks the test's thread until its database is ready,
        // and the work it waits for needs threads of the same pool. The pool grows
        // by about one a second, so without room to begin with every fixture waits
        // on the others.
        ThreadPool.GetMinThreads(out _, out var completionPorts);
        ThreadPool.SetMinThreads(200, completionPorts);
    }

    private readonly string _databaseName = $"okr_tests_{Guid.NewGuid():N}";
    private readonly string? _postgres = Environment.GetEnvironmentVariable(PostgresVariable);

    private string SqlitePath => Path.Combine(Path.GetTempPath(), _databaseName + ".db");

    private bool UsesPostgres => !string.IsNullOrWhiteSpace(_postgres);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        // UseSetting lands in host configuration before Program runs, which
        // ConfigureAppConfiguration does not: Program reads the JWT section while
        // the host is still being built.
        if (UsesPostgres)
        {
            var connection = new NpgsqlConnectionStringBuilder(_postgres) { Database = _databaseName };
            builder.UseSetting("Database:Provider", "Postgres");
            builder.UseSetting("ConnectionStrings:OkrManagementContext", connection.ConnectionString);
        }
        else
        {
            builder.UseSetting("ConnectionStrings:OkrManagementContext", $"Data Source={SqlitePath}");
        }

        // Many of these start at once, each creating its own database; a busy
        // machine can need longer for that than a real start is given.
        builder.UseSetting("Database:StartupWaitSeconds", "60");

        // Only ever signs tokens for this process.
        builder.UseSetting("JWTAuth:SecretKey", "integration-tests-signing-key-0123456789");
        builder.UseSetting("JWTAuth:ValidIssuerURL", "http://localhost");
        builder.UseSetting("JWTAuth:ValidAudienceURL", "http://localhost");
        builder.UseSetting("JWTAuth:AccessTokenMinutes", "60");
        builder.UseSetting("JWTAuth:RefreshTokenDays", "14");
        builder.UseSetting("Seed:Password", SeedPassword);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (!disposing)
        {
            return;
        }

        if (UsesPostgres)
        {
            DropPostgresDatabase();
            return;
        }

        foreach (var path in new[] { SqlitePath, SqlitePath + "-shm", SqlitePath + "-wal" })
        {
            try
            {
                File.Delete(path);
            }
            catch (IOException)
            {
                // The file is still held by a pooled connection; the temp
                // directory can have it.
            }
        }
    }

    private void DropPostgresDatabase()
    {
        // The API's pooled connections would keep the database in use.
        NpgsqlConnection.ClearAllPools();

        var maintenance = new NpgsqlConnectionStringBuilder(_postgres) { Database = "postgres", Pooling = false };
        using var connection = new NpgsqlConnection(maintenance.ConnectionString);
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = $"DROP DATABASE IF EXISTS \"{_databaseName}\" WITH (FORCE)";
        command.ExecuteNonQuery();
    }
}
