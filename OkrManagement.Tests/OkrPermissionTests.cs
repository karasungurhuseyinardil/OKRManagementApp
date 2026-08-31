using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace OkrManagement.Tests;

/// <summary>
/// OKR endpoints follow the permission matrix rather than a role name. Company
/// objectives are written by whoever holds CompanyOKRs - the seeder gives that
/// to Admin alone - while department objectives follow TeamOKRs, which a
/// manager has. Reading company objectives needs only a session.
/// </summary>
public class OkrPermissionTests : ApiTestBase
{
    public OkrPermissionTests(OkrApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Anyone_signed_in_can_read_company_objectives()
    {
        using var client = await CreateUserClientAsync();

        var response = await client.GetAsync("/api/CompanyObjective");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task A_manager_cannot_create_a_company_objective()
    {
        using var manager = await CreateManagerClientAsync();

        var response = await manager.PostAsJsonAsync("/api/CompanyObjective/add", new
        {
            title = "Manager should not file this",
            weight = 10
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task A_manager_cannot_edit_or_delete_a_company_objective()
    {
        using var manager = await CreateManagerClientAsync();

        var update = await manager.PutAsJsonAsync("/api/CompanyObjective/1", new { title = "Renamed" });
        Assert.Equal(HttpStatusCode.Forbidden, update.StatusCode);

        var delete = await manager.DeleteAsync("/api/CompanyObjective/1");
        Assert.Equal(HttpStatusCode.Forbidden, delete.StatusCode);
    }

    [Fact]
    public async Task A_regular_user_cannot_create_a_company_objective()
    {
        using var client = await CreateUserClientAsync();

        var response = await client.PostAsJsonAsync("/api/CompanyObjective/add", new
        {
            title = "A user should not file this either",
            weight = 10
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task An_admin_can_still_create_a_company_objective()
    {
        using var admin = await CreateAdminClientAsync();

        var response = await admin.PostAsJsonAsync("/api/CompanyObjective/add", new
        {
            title = "Admin files this",
            weight = 10
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task A_department_manager_can_file_a_department_objective()
    {
        using var manager = await CreateManagerClientAsync();

        // Two gates, both of which the seeded manager passes: TeamOKRs.Add at the
        // endpoint, and the business rule that only a department manager may file
        // one - the seeder makes them Engineering's.
        var response = await manager.PostAsJsonAsync("/api/OkrObjective/departmentObjectiveCreate", new
        {
            title = "Department objective",
            weight = 10,
            companyObjectiveId = 1,
            createdByUserId = ManagerUserId
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var objectives = await ReadAsync<List<JsonElement>>(
            await manager.GetAsync($"/api/OkrObjective/{ManagerUserId}"));

        Assert.NotNull(objectives);
        Assert.Contains(objectives, o => o.GetProperty("title").GetString() == "Department objective");
    }

    [Fact]
    public async Task A_regular_user_cannot_file_a_department_objective()
    {
        using var client = await CreateUserClientAsync();

        var response = await client.PostAsJsonAsync("/api/OkrObjective/departmentObjectiveCreate", new
        {
            title = "Not a team objective to file",
            weight = 10,
            companyObjectiveId = 1,
            createdByUserId = RegularUserId
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        // Stopped at the endpoint, before any business rule ran.
        Assert.Empty(await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task A_manager_may_edit_but_not_delete_someone_elses_objective()
    {
        using var manager = await CreateManagerClientAsync();
        using var owner = await CreateUserClientAsync();

        var create = await owner.PostAsJsonAsync("/api/OkrObjective/create", new
        {
            title = "Belongs to someone else",
            weight = 10,
            createdByUserId = RegularUserId
        });
        create.EnsureSuccessStatusCode();

        var objectives = await ReadAsync<List<JsonElement>>(
            await owner.GetAsync($"/api/OkrObjective/{RegularUserId}"));
        Assert.NotNull(objectives);

        var objectiveId = objectives
            .Last(o => o.GetProperty("title").GetString() == "Belongs to someone else")
            .GetProperty("id").GetInt32();

        // TeamOKRs.Edit is in the manager's matrix.
        var edit = await manager.PutAsJsonAsync($"/api/OkrObjective/{objectiveId}", new { progress = 55 });
        Assert.Equal(HttpStatusCode.OK, edit.StatusCode);

        // TeamOKRs.Delete is deliberately not, and a role name can no longer
        // stand in for it.
        var delete = await manager.DeleteAsync($"/api/OkrObjective/{objectiveId}");
        Assert.Equal(HttpStatusCode.Forbidden, delete.StatusCode);
    }

    [Fact]
    public async Task An_admin_can_delete_someone_elses_objective()
    {
        using var admin = await CreateAdminClientAsync();
        using var owner = await CreateUserClientAsync();

        var create = await owner.PostAsJsonAsync("/api/OkrObjective/create", new
        {
            title = "An admin may remove this",
            weight = 10,
            createdByUserId = RegularUserId
        });
        create.EnsureSuccessStatusCode();

        var objectives = await ReadAsync<List<JsonElement>>(
            await owner.GetAsync($"/api/OkrObjective/{RegularUserId}"));
        Assert.NotNull(objectives);

        var objectiveId = objectives
            .Last(o => o.GetProperty("title").GetString() == "An admin may remove this")
            .GetProperty("id").GetInt32();

        var delete = await admin.DeleteAsync($"/api/OkrObjective/{objectiveId}");

        Assert.Equal(HttpStatusCode.OK, delete.StatusCode);
    }

    [Fact]
    public async Task The_company_objective_detail_carries_its_key_results()
    {
        using var client = await CreateUserClientAsync();

        var detail = await ReadAsync<JsonElement>(await client.GetAsync("/api/CompanyObjective/2"));

        var withKeyResults = detail.GetProperty("okrObjectives").EnumerateArray()
            .Where(o => o.GetProperty("keyResults").GetArrayLength() > 0)
            .ToList();

        // The seeded objectives under this company objective have key results,
        // and the detail view renders the same expandable card as every other page.
        Assert.NotEmpty(withKeyResults);
    }

    [Fact]
    public async Task Reading_the_org_chart_follows_the_OrganizationTree_permission()
    {
        // Every seeded role has OrganizationTree.View, so nobody loses the chart.
        using var client = await CreateUserClientAsync();

        var response = await client.GetAsync($"/api/User/subordinates/{ManagerUserId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
