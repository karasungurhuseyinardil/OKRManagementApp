using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace OkrManagement.Tests;

/// <summary>Who runs a department, chosen by someone who may edit departments.</summary>
public class DepartmentManagerTests : ApiTestBase
{
    public DepartmentManagerTests(OkrApiFactory factory) : base(factory)
    {
    }

    private static async Task<JsonElement> DepartmentAsync(HttpClient client, string name)
    {
        var departments = (await client.GetFromJsonAsync<JsonElement>("/api/Department")).GetProperty("data");
        return departments.EnumerateArray().Single(d => d.GetProperty("name").GetString() == name);
    }

    [Fact]
    public async Task The_list_names_each_departments_manager()
    {
        using var admin = await CreateAdminClientAsync();

        var engineering = await DepartmentAsync(admin, "Engineering");

        Assert.Equal(ManagerUserId, engineering.GetProperty("departmentManagerId").GetInt32());
        Assert.Equal("John Manager", engineering.GetProperty("departmentManagerName").GetString());
    }

    [Fact]
    public async Task An_administrator_chooses_and_clears_the_manager_and_it_is_audited()
    {
        using var admin = await CreateAdminClientAsync();
        var qa = await DepartmentAsync(admin, "QA");
        var id = qa.GetProperty("id").GetInt32();

        // A plain user can be chosen; the answer says they still need the Manager role.
        var set = await admin.PutAsJsonAsync($"/api/Department/{id}/manager", new { userId = RegularUserId });
        Assert.Equal(HttpStatusCode.OK, set.StatusCode);
        var message = (await set.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("message").GetString();
        Assert.Contains("Manager", message);
        Assert.Equal(RegularUserId, (await DepartmentAsync(admin, "QA")).GetProperty("departmentManagerId").GetInt32());

        var cleared = await admin.PutAsJsonAsync($"/api/Department/{id}/manager", new { userId = (int?)null });
        Assert.Equal(HttpStatusCode.OK, cleared.StatusCode);
        Assert.Equal(JsonValueKind.Null, (await DepartmentAsync(admin, "QA")).GetProperty("departmentManagerId").ValueKind);

        var log = await admin.GetFromJsonAsync<JsonElement>("/api/AuditLog?page=1&pageSize=50");
        var summaries = log.GetProperty("data").GetProperty("items").EnumerateArray()
            .Select(e => e.GetProperty("summary").GetString())
            .ToList();
        Assert.Contains(summaries, s => s!.Contains("QA"));

        // Back as it was, for the other tests sharing this database.
        await admin.PutAsJsonAsync($"/api/Department/{id}/manager", new { userId = ManagerUserId });
    }

    [Fact]
    public async Task Someone_who_does_not_exist_cannot_run_a_department()
    {
        using var admin = await CreateAdminClientAsync();
        var id = (await DepartmentAsync(admin, "QA")).GetProperty("id").GetInt32();

        var response = await admin.PutAsJsonAsync($"/api/Department/{id}/manager", new { userId = 999_999 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_manager_without_the_right_to_edit_departments_cannot_choose()
    {
        using var admin = await CreateAdminClientAsync();
        var id = (await DepartmentAsync(admin, "QA")).GetProperty("id").GetInt32();
        using var manager = await CreateManagerClientAsync();

        var response = await manager.PutAsJsonAsync($"/api/Department/{id}/manager", new { userId = OtherRegularUserId });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
