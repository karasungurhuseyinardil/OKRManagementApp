using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace OkrManagement.Tests;

/// <summary>
/// Each company sees only itself. An administrator sees every company, or one
/// they pick with the X-Company-Id header; nobody else can reach past their own.
/// </summary>
public class CompanyIsolationTests : ApiTestBase
{
    private const string OtherCompanyPassword = "Other-company-pass-1";

    public CompanyIsolationTests(OkrApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task A_user_of_another_company_sees_only_their_own_people_and_departments()
    {
        var (companyId, email) = await CreateCompanyWithUserAsync("Isolated Co A", "Finance");

        using var outsider = await CreateClientAsAsync(email, OtherCompanyPassword);

        var users = await UsersPageAsync(outsider);
        var emails = users.GetProperty("items").EnumerateArray()
            .Select(u => u.GetProperty("emailAddress").GetString())
            .ToList();

        Assert.Contains(email, emails);
        Assert.DoesNotContain("admin@example.com", emails);
        Assert.All(users.GetProperty("items").EnumerateArray(),
            u => Assert.Equal(companyId, u.GetProperty("companyId").GetInt32()));

        var departments = await ListAsync(outsider, "/api/Department");
        Assert.Equal(["Finance"], departments.Select(d => d.GetProperty("name").GetString()));

        var companies = await ListAsync(outsider, "/api/Company");
        Assert.Equal([companyId], companies.Select(c => c.GetProperty("id").GetInt32()));
    }

    [Fact]
    public async Task Another_company_cannot_open_a_user_or_objectives_it_does_not_own()
    {
        var (_, email) = await CreateCompanyWithUserAsync("Isolated Co B", "Operations");

        using var outsider = await CreateClientAsAsync(email, OtherCompanyPassword);

        var detail = await outsider.GetAsync($"/api/User/{RegularUserId}");
        Assert.Equal(HttpStatusCode.NotFound, detail.StatusCode);

        var companyObjectives = await ListAsync(outsider, "/api/CompanyObjective");
        Assert.Empty(companyObjectives);

        // Nobody in another company is on their team.
        var objectives = await outsider.GetAsync($"/api/OkrObjective/{RegularUserId}");
        Assert.Equal(HttpStatusCode.Forbidden, objectives.StatusCode);
    }

    [Fact]
    public async Task Two_companies_may_each_have_a_department_of_the_same_name()
    {
        var (_, first) = await CreateCompanyWithUserAsync("Same Name Co 1", "Sales");
        var (_, second) = await CreateCompanyWithUserAsync("Same Name Co 2", "Sales");

        Assert.NotEqual(first, second);
    }

    [Fact]
    public async Task An_administrator_cannot_put_a_manager_from_another_company_over_someone()
    {
        var (companyId, _) = await CreateCompanyWithUserAsync("Isolated Co C", "Legal");

        using var admin = await CreateAdminClientAsync();
        admin.DefaultRequestHeaders.Add("X-Company-Id", companyId.ToString());

        var response = await admin.PostAsJsonAsync("/api/User/create", new
        {
            firstName = "Cross",
            lastName = "Line",
            emailAddress = "cross.line@isolated.test",
            password = OtherCompanyPassword,
            managerID = ManagerUserId
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task The_administrator_sees_every_company_until_they_pick_one()
    {
        var (companyId, email) = await CreateCompanyWithUserAsync("Isolated Co D", "Quality");

        using var admin = await CreateAdminClientAsync();
        var all = await UsersPageAsync(admin);
        var allEmails = all.GetProperty("items").EnumerateArray().Select(u => u.GetProperty("emailAddress").GetString()).ToList();

        Assert.Contains(email, allEmails);
        Assert.Contains("admin@example.com", allEmails);

        admin.DefaultRequestHeaders.Add("X-Company-Id", companyId.ToString());
        var picked = await UsersPageAsync(admin);

        Assert.Equal([email], picked.GetProperty("items").EnumerateArray().Select(u => u.GetProperty("emailAddress").GetString()));
    }

    [Fact]
    public async Task A_header_naming_another_company_changes_nothing_for_a_non_administrator()
    {
        var (_, email) = await CreateCompanyWithUserAsync("Isolated Co E", "Support");

        using var outsider = await CreateClientAsAsync(email, OtherCompanyPassword);
        outsider.DefaultRequestHeaders.Add("X-Company-Id", "1");

        var users = await UsersPageAsync(outsider);

        Assert.DoesNotContain(users.GetProperty("items").EnumerateArray(),
            u => u.GetProperty("emailAddress").GetString() == "admin@example.com");
    }

    [Fact]
    public async Task Only_the_administrator_creates_companies()
    {
        using var manager = await CreateManagerClientAsync();

        var response = await manager.PostAsJsonAsync("/api/Company", new { name = "Not Allowed Co" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task People_of_a_deactivated_company_cannot_sign_in()
    {
        var (companyId, email) = await CreateCompanyWithUserAsync("Isolated Co F", "Design");

        using var admin = await CreateAdminClientAsync();
        var update = await admin.PutAsJsonAsync($"/api/Company/{companyId}", new { name = "Isolated Co F", isActive = false });
        update.EnsureSuccessStatusCode();

        using var client = CreateClient();
        var login = await client.PostAsJsonAsync("/api/Auth/login", new { email, password = OtherCompanyPassword });

        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
    }

    [Fact]
    public async Task Switching_a_company_off_keeps_its_name()
    {
        var (companyId, _) = await CreateCompanyWithUserAsync("Isolated Co G", "Sales");

        using var admin = await CreateAdminClientAsync();
        var update = await admin.PutAsJsonAsync($"/api/Company/{companyId}", new { isActive = false });
        update.EnsureSuccessStatusCode();

        var list = await ReadAsync<JsonElement>(await admin.GetAsync("/api/Company"));
        var companies = list.ValueKind == JsonValueKind.Array ? list : list.GetProperty("data");
        var company = companies
            .EnumerateArray()
            .Single(c => c.GetProperty("id").GetInt32() == companyId);

        Assert.Equal("Isolated Co G", company.GetProperty("name").GetString());
        Assert.False(company.GetProperty("isActive").GetBoolean());
    }

    /// <summary>
    /// A new company with one department and one manager in it, made by the
    /// administrator working inside that company.
    /// </summary>
    private async Task<(int CompanyId, string Email)> CreateCompanyWithUserAsync(string companyName, string departmentName)
    {
        using var admin = await CreateAdminClientAsync();

        var created = await admin.PostAsJsonAsync("/api/Company", new { name = companyName });
        created.EnsureSuccessStatusCode();
        var body = await ReadAsync<JsonElement>(created);
        var companyId = (body.TryGetProperty("data", out var data) ? data : body).GetProperty("id").GetInt32();

        admin.DefaultRequestHeaders.Add("X-Company-Id", companyId.ToString());

        (await admin.PostAsJsonAsync("/api/Department", new { name = departmentName })).EnsureSuccessStatusCode();
        var departmentId = (await ListAsync(admin, "/api/Department")).Single().GetProperty("id").GetInt32();

        var email = $"{Guid.NewGuid():N}@isolated.test";
        var user = await admin.PostAsJsonAsync("/api/User/create", new
        {
            firstName = "Other",
            lastName = "Person",
            emailAddress = email,
            password = OtherCompanyPassword,
            departmentID = departmentId,
            // Manager: allowed to list people, so the tests can see what the list holds.
            roleId = 2
        });
        user.EnsureSuccessStatusCode();

        return (companyId, email);
    }

    /// <summary>The first hundred people the caller may see. The listing sits under "data".</summary>
    private static async Task<JsonElement> UsersPageAsync(HttpClient client)
    {
        var response = await client.GetAsync("/api/User/all?page=1&pageSize=100");
        response.EnsureSuccessStatusCode();

        return (await ReadAsync<JsonElement>(response)).GetProperty("data");
    }

    /// <summary>A list endpoint's items, whether it answers with a bare array or an envelope.</summary>
    private static async Task<List<JsonElement>> ListAsync(HttpClient client, string url)
    {
        var response = await client.GetAsync(url);
        response.EnsureSuccessStatusCode();

        var body = await ReadAsync<JsonElement>(response);
        var list = body.ValueKind == JsonValueKind.Array ? body : body.GetProperty("data");

        return list.EnumerateArray().ToList();
    }
}
