using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace OkrManagement.Tests;

/// <summary>An API whose database cannot be opened: its folder does not exist until a test makes it.</summary>
public sealed class UnreachableDatabaseFactory : WebApplicationFactory<Program>
{
    public string Folder { get; } = Path.Combine(Path.GetTempPath(), $"okr_missing_{Guid.NewGuid():N}");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:OkrManagementContext", $"Data Source={Path.Combine(Folder, "okr.db")}");
        builder.UseSetting("Database:StartupWaitSeconds", "1");
        builder.UseSetting("JWTAuth:SecretKey", "integration-tests-signing-key-0123456789");
        builder.UseSetting("JWTAuth:ValidIssuerURL", "http://localhost");
        builder.UseSetting("JWTAuth:ValidAudienceURL", "http://localhost");
        builder.UseSetting("Seed:Password", OkrApiFactory.SeedPassword);
    }
}

public class DatabaseOutageTests(UnreachableDatabaseFactory factory) : IClassFixture<UnreachableDatabaseFactory>
{
    [Fact]
    public async Task Without_its_database_the_api_still_answers_and_says_what_is_wrong()
    {
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("Accept-Language", "en");

        var signIn = await client.PostAsJsonAsync("/api/Auth/login",
            new { email = "admin@example.com", password = OkrApiFactory.SeedPassword });
        var body = await signIn.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, signIn.StatusCode);
        Assert.Equal("The server is not ready yet. Try again shortly.", body.GetProperty("message").GetString());

        // 200, so the host does not restart an API that is not the problem.
        var health = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
        Assert.Equal("Degraded", await health.Content.ReadAsStringAsync());
    }
}
