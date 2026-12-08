using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;

namespace OkrManagement.Tests;

/// <summary>A deployed API: Production, with the seed password it was given.</summary>
public class ProductionApiFactory : OkrApiFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseEnvironment("Production");
    }
}

/// <summary>A deployed API that was not given a seed password.</summary>
public class UnseededProductionApiFactory : OkrApiFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseEnvironment("Production");
        builder.UseSetting("Seed:Password", "");
    }
}

/// <summary>
/// The seeded accounts open only with the configured password, and the host's health probe must reach the API
/// without signing in.
/// </summary>
public class DeploymentTests(ProductionApiFactory factory) : IClassFixture<ProductionApiFactory>
{
    [Fact]
    public async Task Seeded_accounts_take_the_configured_password()
    {
        using var client = factory.CreateClient();

        var configured = await client.PostAsJsonAsync("/api/Auth/login",
            new { email = "admin@example.com", password = OkrApiFactory.SeedPassword });
        var wrong = await client.PostAsJsonAsync("/api/Auth/login",
            new { email = "admin@example.com", password = "not-the-password" });

        Assert.Equal(HttpStatusCode.OK, configured.StatusCode);
        Assert.NotEqual(HttpStatusCode.OK, wrong.StatusCode);
    }

    [Fact]
    public async Task Health_answers_without_a_token()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}

public class UnseededDeploymentTests(UnseededProductionApiFactory factory) : IClassFixture<UnseededProductionApiFactory>
{
    [Fact]
    public async Task Without_a_seed_password_no_account_is_created()
    {
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/Auth/login",
            new { email = "admin@example.com", password = OkrApiFactory.SeedPassword });

        Assert.NotEqual(HttpStatusCode.OK, response.StatusCode);
    }
}
