using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using OkrManagement.Common.Enum;

namespace OkrManagement.Tests;

/// <summary>
/// The log answers "who did this, and when". It is written by the API when an
/// action succeeds, never by a client, and only readable with the audit
/// permission.
/// </summary>
public class AuditLogTests : ApiTestBase
{
    public AuditLogTests(OkrApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task A_regular_user_cannot_read_the_log()
    {
        using var client = await CreateUserClientAsync();

        var response = await client.GetAsync("/api/AuditLog");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task A_manager_cannot_read_the_log_either()
    {
        using var client = await CreateManagerClientAsync();

        var response = await client.GetAsync("/api/AuditLog");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Deactivating_a_user_is_recorded_with_who_did_it()
    {
        using var admin = await CreateAdminClientAsync();

        (await admin.PutAsJsonAsync($"/api/User/{OtherRegularUserId}", new
        {
            isActive = false
        })).EnsureSuccessStatusCode();

        var page = await ReadPageAsync(admin, "/api/AuditLog?action=UserDeactivated");

        var entry = page.GetProperty("items").EnumerateArray().First();

        // The action is identified by its number; the name is worded for the
        // reader, so it is the Turkish one by default.
        Assert.Equal((int)AuditAction.UserDeactivated, entry.GetProperty("action").GetInt32());
        Assert.Equal("Kullanıcı pasife alındı", entry.GetProperty("actionName").GetString());
        Assert.Equal("admin@example.com", entry.GetProperty("actorEmail").GetString());
        Assert.Equal("User", entry.GetProperty("entityType").GetString());
        Assert.Equal(OtherRegularUserId, entry.GetProperty("entityId").GetInt32());
        Assert.Contains("test@example.com", entry.GetProperty("summary").GetString());
    }

    [Fact]
    public async Task Assigning_a_role_is_recorded()
    {
        using var admin = await CreateAdminClientAsync();

        (await admin.PostAsync($"/api/User/{RegularUserId}/roles/2", null)).EnsureSuccessStatusCode();

        var page = await ReadPageAsync(admin, "/api/AuditLog?action=RoleAssigned");

        Assert.True(page.GetProperty("totalCount").GetInt32() > 0);
        Assert.Contains(page.GetProperty("items").EnumerateArray(),
            e => e.GetProperty("summary").GetString()!.Contains("user@example.com"));
        Assert.All(page.GetProperty("items").EnumerateArray(),
            e => Assert.DoesNotContain(" 2 ", e.GetProperty("summary").GetString()));
    }

    [Fact]
    public async Task Deleting_an_objective_is_recorded()
    {
        using var admin = await CreateAdminClientAsync();
        using var owner = await CreateUserClientAsync();

        var create = await owner.PostAsJsonAsync("/api/OkrObjective/create", new
        {
            title = "Audited deletion",
            weight = 10,
            createdByUserId = RegularUserId
        });
        create.EnsureSuccessStatusCode();

        var objectives = await ReadAsync<List<JsonElement>>(
            await owner.GetAsync($"/api/OkrObjective/{RegularUserId}"));
        Assert.NotNull(objectives);

        var objectiveId = objectives
            .Last(o => o.GetProperty("title").GetString() == "Audited deletion")
            .GetProperty("id").GetInt32();

        (await owner.DeleteAsync($"/api/OkrObjective/{objectiveId}")).EnsureSuccessStatusCode();

        var page = await ReadPageAsync(admin, "/api/AuditLog?action=ObjectiveDeleted");

        var entry = page.GetProperty("items").EnumerateArray()
            .First(e => e.GetProperty("summary").GetString()!.Contains("Audited deletion"));

        // Recorded against whoever performed it, not against the admin reading it.
        Assert.Equal("user@example.com", entry.GetProperty("actorEmail").GetString());
    }

    [Fact]
    public async Task A_password_change_is_recorded()
    {
        using var admin = await CreateAdminClientAsync();

        // Its own account: changing a seeded user's password would leave every
        // other test in this class unable to sign in as them.
        const string email = "changes.their.password@example.com";
        const string password = "changesthem123";

        (await admin.PostAsJsonAsync("/api/User/create", new
        {
            firstName = "Changes",
            lastName = "Password",
            emailAddress = email,
            password,
            roleId = 3,
            departmentID = 1
        })).EnsureSuccessStatusCode();

        using var user = await CreateClientAsAsync(email, password);

        (await user.PostAsJsonAsync("/api/Auth/change-password", new
        {
            currentPassword = password,
            newPassword = "a-password-they-picked"
        })).EnsureSuccessStatusCode();

        var page = await ReadPageAsync(admin, "/api/AuditLog?action=PasswordChanged");

        Assert.Contains(page.GetProperty("items").EnumerateArray(),
            e => e.GetProperty("summary").GetString()!.Contains(email));
    }

    [Fact]
    public async Task The_log_is_paged_and_searchable()
    {
        using var admin = await CreateAdminClientAsync();

        // Something to find, whatever else these tests have written.
        (await admin.PostAsJsonAsync("/api/User/create", new
        {
            firstName = "Searchable",
            lastName = "Person",
            emailAddress = "searchable.person@example.com",
            password = "searchable123",
            roleId = 3,
            departmentID = 1
        })).EnsureSuccessStatusCode();

        var searched = await ReadPageAsync(admin, "/api/AuditLog?search=searchable.person");
        Assert.Equal(1, searched.GetProperty("totalCount").GetInt32());

        var firstPage = await ReadPageAsync(admin, "/api/AuditLog?page=1&pageSize=1");
        Assert.Equal(1, firstPage.GetProperty("items").GetArrayLength());
        Assert.Equal(1, firstPage.GetProperty("pageSize").GetInt32());
    }

    [Fact]
    public async Task The_search_ignores_case_and_Turkish_letters()
    {
        using var admin = await CreateAdminClientAsync();

        // Summaries are written in Turkish, so searching them has to fold the
        // same way the user list does.
        (await admin.PostAsJsonAsync("/api/User/create", new
        {
            firstName = "Şükrü",
            lastName = "Çelik",
            emailAddress = "sukru.celik@example.com",
            password = "sukrucelik123",
            roleId = 3,
            departmentID = 1
        })).EnsureSuccessStatusCode();

        foreach (var term in new[] { "kullanıcı oluşturuldu", "KULLANICI", "kullanici olusturuldu" })
        {
            var page = await ReadPageAsync(admin, $"/api/AuditLog?search={Uri.EscapeDataString(term)}");

            Assert.Contains(page.GetProperty("items").EnumerateArray(),
                e => e.GetProperty("summary").GetString()!.Contains("Şükrü"));
        }
    }

    [Fact]
    public async Task Nothing_is_recorded_for_an_action_that_failed()
    {
        using var admin = await CreateAdminClientAsync();

        var before = await ReadPageAsync(admin, "/api/AuditLog?action=ObjectiveDeleted");
        var countBefore = before.GetProperty("totalCount").GetInt32();

        var missing = await admin.DeleteAsync("/api/OkrObjective/999999");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);

        var after = await ReadPageAsync(admin, "/api/AuditLog?action=ObjectiveDeleted");

        Assert.Equal(countBefore, after.GetProperty("totalCount").GetInt32());
    }

    private async Task<JsonElement> ReadPageAsync(HttpClient client, string url)
    {
        var response = await client.GetAsync(url);
        response.EnsureSuccessStatusCode();

        return (await ReadAsync<JsonElement>(response)).GetProperty("data");
    }
}
