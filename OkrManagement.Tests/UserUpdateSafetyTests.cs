using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace OkrManagement.Tests;

/// <summary>
/// An update names only what it changes. Leaving the manager out keeps the
/// reporting line, a manager has to make sense, and Users.Edit alone cannot
/// hand anyone a role: that takes the same permission as assigning one.
/// </summary>
public class UserUpdateSafetyTests : ApiTestBase
{
    public UserUpdateSafetyTests(OkrApiFactory factory) : base(factory)
    {
    }

    private static async Task<int?> ManagerOfAsync(HttpClient client, int userId)
    {
        var body = await client.GetFromJsonAsync<JsonElement>($"/api/User/{userId}");
        var manager = body.GetProperty("data").GetProperty("managerId");
        return manager.ValueKind == JsonValueKind.Null ? null : manager.GetInt32();
    }

    private async Task<int> CreateUserAsync(HttpClient admin, string email, int roleId = 3, int? managerId = null)
    {
        (await admin.PostAsJsonAsync("/api/User/create", new
        {
            firstName = "Safety",
            lastName = "Check",
            emailAddress = email,
            password = "safety-check-123",
            roleId,
            departmentID = 1,
            managerID = managerId
        })).EnsureSuccessStatusCode();

        var page = await admin.GetFromJsonAsync<JsonElement>($"/api/User/all?search={Uri.EscapeDataString(email)}");
        return page.GetProperty("data").GetProperty("items")[0].GetProperty("id").GetInt32();
    }

    [Fact]
    public async Task An_update_without_a_manager_keeps_the_one_there_is()
    {
        using var admin = await CreateAdminClientAsync();
        var id = await CreateUserAsync(admin, "keeps.manager@example.com", managerId: ManagerUserId);

        (await admin.PutAsJsonAsync($"/api/User/{id}", new { isActive = false })).EnsureSuccessStatusCode();
        (await admin.PutAsJsonAsync($"/api/User/{id}", new { firstName = "Renamed" })).EnsureSuccessStatusCode();

        Assert.Equal(ManagerUserId, await ManagerOfAsync(admin, id));
    }

    [Fact]
    public async Task A_manager_of_zero_removes_the_manager()
    {
        using var admin = await CreateAdminClientAsync();
        var id = await CreateUserAsync(admin, "loses.manager@example.com", managerId: ManagerUserId);

        (await admin.PutAsJsonAsync($"/api/User/{id}", new { managerID = 0 })).EnsureSuccessStatusCode();

        Assert.Null(await ManagerOfAsync(admin, id));
    }

    [Fact]
    public async Task A_user_cannot_manage_themselves_or_their_own_manager()
    {
        using var admin = await CreateAdminClientAsync();
        var lead = await CreateUserAsync(admin, "cycle.lead@example.com");
        var report = await CreateUserAsync(admin, "cycle.report@example.com", managerId: lead);

        var self = await admin.PutAsJsonAsync($"/api/User/{lead}", new { managerID = lead });
        var loop = await admin.PutAsJsonAsync($"/api/User/{lead}", new { managerID = report });
        var missing = await admin.PutAsJsonAsync($"/api/User/{lead}", new { managerID = 999999 });

        Assert.Equal(HttpStatusCode.BadRequest, self.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, loop.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        Assert.Null(await ManagerOfAsync(admin, lead));
    }

    [Fact]
    public async Task Users_Edit_alone_cannot_grant_a_role()
    {
        using var admin = await CreateAdminClientAsync();

        (await admin.PostAsJsonAsync("/api/Role", new
        {
            name = "User Editors",
            permissions = new[] { "Users.View", "Users.Add", "Users.Edit" }
        })).EnsureSuccessStatusCode();

        var roles = await admin.GetFromJsonAsync<JsonElement>("/api/Role");
        var editorRole = roles.GetProperty("data").EnumerateArray()
            .First(r => r.GetProperty("name").GetString() == "User Editors")
            .GetProperty("id").GetInt32();

        await CreateUserAsync(admin, "user.editor@example.com", editorRole);
        var target = await CreateUserAsync(admin, "promotion.target@example.com");

        using var editor = await CreateClientAsAsync("user.editor@example.com", "safety-check-123");

        var promote = await editor.PutAsJsonAsync($"/api/User/{target}", new { roleId = 1 });
        var createAdmin = await editor.PostAsJsonAsync("/api/User/create", new
        {
            firstName = "Would",
            lastName = "BeAdmin",
            emailAddress = "would.be.admin@example.com",
            password = "would-be-admin-1",
            roleId = 1,
            departmentID = 1
        });
        var sameRole = await editor.PutAsJsonAsync($"/api/User/{target}", new { roleId = 3, firstName = "Edited" });
        var plainUser = await editor.PostAsJsonAsync("/api/User/create", new
        {
            firstName = "Plain",
            lastName = "User",
            emailAddress = "plain.user.by.editor@example.com",
            password = "plain-user-123",
            roleId = 3,
            departmentID = 1
        });

        Assert.Equal(HttpStatusCode.Forbidden, promote.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, createAdmin.StatusCode);
        Assert.Equal(HttpStatusCode.OK, sameRole.StatusCode);
        Assert.Equal(HttpStatusCode.OK, plainUser.StatusCode);
    }
}
