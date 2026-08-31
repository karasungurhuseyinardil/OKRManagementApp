using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace OkrManagement.Tests;

/// <summary>
/// Boots the API against a throwaway SQLite file, one per fixture, so tests see
/// exactly the seeded data and never touch the developer's database.
/// Program applies migrations and seeds on startup, so nothing else is needed.
/// </summary>
public class OkrApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databasePath =
        Path.Combine(Path.GetTempPath(), $"okr-tests-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        // UseSetting lands in host configuration before Program runs, which
        // ConfigureAppConfiguration does not: Program reads the JWT section while
        // the host is still being built.
        builder.UseSetting("ConnectionStrings:OkrManagementContext", $"Data Source={_databasePath}");

        // Only ever signs tokens for this process.
        builder.UseSetting("JWTAuth:SecretKey", "integration-tests-signing-key-0123456789");
        builder.UseSetting("JWTAuth:ValidIssuerURL", "http://localhost");
        builder.UseSetting("JWTAuth:ValidAudienceURL", "http://localhost");
        builder.UseSetting("JWTAuth:AccessTokenMinutes", "60");
        builder.UseSetting("JWTAuth:RefreshTokenDays", "14");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (!disposing)
        {
            return;
        }

        foreach (var path in new[] { _databasePath, _databasePath + "-shm", _databasePath + "-wal" })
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
}
