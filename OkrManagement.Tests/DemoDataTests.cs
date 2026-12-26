using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OkrManagement.Common.Measures;
using OkrManagement.DataAccess.Concrete.Context;
using OkrManagement.DataAccess.Seed;

namespace OkrManagement.Tests;

public class DemoDataApiFactory : OkrApiFactory
{
    public static readonly string DemoPassword = $"demo-{Guid.NewGuid():N}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("Seed:DemoData", "true");
        builder.UseSetting("Seed:DemoPassword", DemoPassword);
        builder.UseSetting("Demo:LoginEnabled", "true");
    }
}

/// <summary>
/// The demo companies arrive whole, each on its own: its people sign in with the
/// demo password and see only their company, and the OKRs cascade from the CEO down.
/// </summary>
public class DemoDataTests : IClassFixture<DemoDataApiFactory>
{
    private static readonly string[] DemoCompanies = ["Logo Yazılım", "Eczacıbaşı", "Danone Türkiye", "Henkel USA"];

    private readonly DemoDataApiFactory _factory;

    public DemoDataTests(DemoDataApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Every_demo_company_is_added_next_to_the_existing_one()
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<OkrManagementContext>();

        var names = await context.Companies.Select(c => c.Name).ToListAsync();
        Assert.All(DemoCompanies, name => Assert.Contains(name, names));
        Assert.Equal(DemoCompanies.Length + 1, names.Count);

        // The original accounts are untouched.
        Assert.True(await context.Users.AnyAsync(u => u.EmailAddress == "admin@example.com" && u.CompanyId == 1));

        foreach (var name in DemoCompanies)
        {
            var companyId = await context.Companies.Where(c => c.Name == name).Select(c => c.Id).SingleAsync();
            var users = await context.Users.Where(u => u.CompanyId == companyId).ToListAsync();

            Assert.True(users.Count >= 50, $"{name} has {users.Count} people.");
            Assert.Single(users, u => u.ManagerID == null);
            Assert.All(users.Where(u => u.ManagerID != null),
                u => Assert.Contains(users, m => m.Id == u.ManagerID));

            var departments = await context.Departments.Where(d => d.CompanyId == companyId).ToListAsync();
            Assert.NotEmpty(departments);
            Assert.All(departments, d => Assert.Contains(users, u => u.Id == d.DepartmentManagerID));

            var objectives = await context.OkrObjectives.Where(o => o.CompanyId == companyId).ToListAsync();
            Assert.True(objectives.Count > 100, $"{name} has {objectives.Count} objectives.");
            Assert.Contains(objectives, o => o.Progress > 0 && o.Progress < 100);
            Assert.Contains(objectives, o => o.StatusId == 3);
        }
    }

    [Fact]
    public async Task Running_it_again_adds_nothing()
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<OkrManagementContext>();
        var before = await context.Users.CountAsync();

        var added = await DemoDataSeeder.SeedAsync(context, DemoDataApiFactory.DemoPassword);

        Assert.Empty(added);
        Assert.Equal(before, await context.Users.CountAsync());
    }

    [Fact]
    public async Task A_demo_user_signs_in_and_sees_only_their_company()
    {
        using var client = await SignInAsync("sebnem.dinc@danone-demo.test");

        var response = await client.GetAsync("/api/User/all?page=1&pageSize=100");
        response.EnsureSuccessStatusCode();
        var users = (await response.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("data").GetProperty("items").EnumerateArray()
            .Select(u => u.GetProperty("emailAddress").GetString()!)
            .ToList();

        Assert.True(users.Count >= 50);
        Assert.All(users, email => Assert.EndsWith("@danone-demo.test", email));
    }

    [Theory]
    [InlineData("manager", "tr", "@logo-demo.test", true)]
    [InlineData("member", "tr", "@logo-demo.test", false)]
    [InlineData("manager", "en", "@henkel-demo.test", true)]
    [InlineData("member", "en", "@henkel-demo.test", false)]
    public async Task A_visitor_signs_in_to_a_demo_account_without_a_password(
        string account, string language, string domain, bool leads)
    {
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("Accept-Language", language);

        var offer = await client.GetFromJsonAsync<JsonElement>("/api/Auth/demo");
        Assert.True(offer.GetProperty("available").GetBoolean());

        var response = await client.PostAsJsonAsync("/api/Auth/demo-login", new { account });
        response.EnsureSuccessStatusCode();
        var token = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString()!;
        var claims = new JwtSecurityTokenHandler().ReadJwtToken(token).Claims.ToList();

        Assert.Contains(claims, c => c.Value.EndsWith(domain));
        Assert.Equal(leads, claims.Any(c => c.Value == "TeamOKRs.Edit"));
        Assert.DoesNotContain(claims, c => c.Value is "Admin" or "Users.Edit" or "Users.Add");

        client.DefaultRequestHeaders.Authorization = new("Bearer", token);
        var company = await client.GetAsync("/api/CompanyObjective");
        company.EnsureSuccessStatusCode();
    }

    [Theory]
    [InlineData("admin")]
    [InlineData("admin@example.com")]
    [InlineData("duygu.korkmaz@logo-demo.test")]
    [InlineData(null)]
    public async Task No_other_account_opens_that_way(string? account)
    {
        using var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/Auth/demo-login", new { account });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Without_the_switch_there_is_no_demo_login()
    {
        using var plain = new OkrApiFactory();
        using (var scope = plain.Services.CreateScope())
        {
            await DemoDataSeeder.SeedAsync(
                scope.ServiceProvider.GetRequiredService<OkrManagementContext>(), DemoDataApiFactory.DemoPassword);
        }

        using var client = plain.CreateClient();
        var offer = await client.GetFromJsonAsync<JsonElement>("/api/Auth/demo");
        var response = await client.PostAsJsonAsync("/api/Auth/demo-login", new { account = "manager" });

        Assert.False(offer.GetProperty("available").GetBoolean());
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task The_seeded_progress_is_what_the_rollup_would_derive()
    {
        // A database without the demo data at startup, so the rollup that runs
        // there has not already corrected anything.
        using var plain = new OkrApiFactory();
        using var scope = plain.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<OkrManagementContext>();

        var added = await DemoDataSeeder.SeedAsync(context, DemoDataApiFactory.DemoPassword);
        Assert.Equal(DemoCompanies, added);

        context.ChangeTracker.Clear();
        var before = await DemoProgressAsync(context);

        var rollup = scope.ServiceProvider.GetRequiredService<OkrManagement.Business.Abstract.IProgressRollupService>();
        await rollup.RecalculateAllAsync();

        using var after = plain.Services.CreateScope();
        Assert.Equal(before, await DemoProgressAsync(after.ServiceProvider.GetRequiredService<OkrManagementContext>()));
    }

    [Fact]
    public async Task Demo_key_results_are_measured_and_older_ones_are_filled_in()
    {
        using var plain = new OkrApiFactory();
        using var scope = plain.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<OkrManagementContext>();
        await DemoDataSeeder.SeedAsync(context, DemoDataApiFactory.DemoPassword);
        context.ChangeTracker.Clear();

        await AssertMeasuresAgreeAsync(context);
        var before = await DemoProgressAsync(context);

        // As an earlier version left them: a percentage and nothing else.
        var owners = await context.Users.Where(u => u.CompanyId > 1).Select(u => u.Id).ToListAsync();
        await context.KeyResults.Where(kr => owners.Contains(kr.OwnerId)).ExecuteUpdateAsync(set => set
            .SetProperty(kr => kr.StartValue, (decimal?)null)
            .SetProperty(kr => kr.TargetValue, (decimal?)null)
            .SetProperty(kr => kr.CurrentValue, (decimal?)null)
            .SetProperty(kr => kr.Unit, (string?)null));

        var filled = await DemoDataSeeder.MeasureExistingAsync(context);

        Assert.Equal(await context.KeyResults.CountAsync(kr => kr.Owner.CompanyId > 1), filled);
        await AssertMeasuresAgreeAsync(context);
        Assert.Equal(before, await DemoProgressAsync(context));
        Assert.Equal(0, await DemoDataSeeder.MeasureExistingAsync(context));
    }

    private static async Task AssertMeasuresAgreeAsync(OkrManagementContext context)
    {
        var keyResults = await context.KeyResults.AsNoTracking().Where(kr => kr.Owner.CompanyId > 1).ToListAsync();

        Assert.NotEmpty(keyResults);
        Assert.Contains(keyResults, kr => kr.Unit == "%");
        Assert.DoesNotContain(keyResults, kr => kr.Unit is { Length: > 20 });
        Assert.All(keyResults, kr => Assert.Equal(
            kr.Progress, KeyResultMeasure.ProgressOf(kr.StartValue!.Value, kr.TargetValue!.Value, kr.CurrentValue!.Value)));
    }

    /// <summary>Every progress figure of the demo companies, keyed by what it belongs to.</summary>
    private static async Task<Dictionary<string, int?>> DemoProgressAsync(OkrManagementContext context)
    {
        var figures = new Dictionary<string, int?>();

        foreach (var o in await context.OkrObjectives.AsNoTracking().Where(o => o.CompanyId > 1).ToListAsync())
        {
            figures[$"objective {o.Id}"] = o.Progress;
        }

        foreach (var c in await context.CompanyObjectives.AsNoTracking().Where(c => c.CompanyId > 1).ToListAsync())
        {
            figures[$"company objective {c.Id}"] = c.Progress;
        }

        foreach (var k in await context.KeyResults.AsNoTracking().Where(k => k.OkrObjective.CompanyId > 1).ToListAsync())
        {
            figures[$"key result {k.Id}"] = k.Progress;
        }

        Assert.True(figures.Count > 2000);
        return figures;
    }

    private async Task<HttpClient> SignInAsync(string email)
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/Auth/login", new { email, password = DemoDataApiFactory.DemoPassword });
        response.EnsureSuccessStatusCode();

        var token = (await response.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("token").GetString();
        client.DefaultRequestHeaders.Authorization = new("Bearer", token);
        return client;
    }
}
