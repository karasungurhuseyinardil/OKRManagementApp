using System.Net.Http.Json;
using System.Text.Json;

namespace OkrManagement.Tests;

/// <summary>
/// The user list grows with the organization, so it is paged and searchable
/// rather than returned whole, and the dashboard counts come from the database.
/// </summary>
public class UserListingTests : ApiTestBase
{
    public UserListingTests(OkrApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task The_listing_returns_a_page_and_the_total()
    {
        using var client = await CreateAdminClientAsync();

        var page = await ReadPageAsync(client, "/api/User/all?page=1&pageSize=2");

        Assert.Equal(2, page.GetProperty("pageSize").GetInt32());
        Assert.Equal(1, page.GetProperty("page").GetInt32());
        Assert.Equal(2, page.GetProperty("items").GetArrayLength());

        // Four users are seeded, so there is more than one page of two.
        Assert.True(page.GetProperty("totalCount").GetInt32() >= 4);
        Assert.True(page.GetProperty("totalPages").GetInt32() >= 2);
        Assert.True(page.GetProperty("hasNext").GetBoolean());
        Assert.False(page.GetProperty("hasPrevious").GetBoolean());
    }

    [Fact]
    public async Task Pages_do_not_repeat_or_skip_a_user()
    {
        using var client = await CreateAdminClientAsync();

        var first = await ReadPageAsync(client, "/api/User/all?page=1&pageSize=2");
        var second = await ReadPageAsync(client, "/api/User/all?page=2&pageSize=2");

        var firstIds = IdsOf(first);
        var secondIds = IdsOf(second);

        Assert.Empty(firstIds.Intersect(secondIds));
        Assert.Equal(4, firstIds.Concat(secondIds).Distinct().Count());
    }

    [Fact]
    public async Task A_page_size_beyond_the_limit_is_clamped()
    {
        using var client = await CreateAdminClientAsync();

        var page = await ReadPageAsync(client, "/api/User/all?page=1&pageSize=5000");

        Assert.Equal(100, page.GetProperty("pageSize").GetInt32());
    }

    [Fact]
    public async Task Page_zero_is_treated_as_the_first_page()
    {
        using var client = await CreateAdminClientAsync();

        var page = await ReadPageAsync(client, "/api/User/all?page=0&pageSize=2");

        Assert.Equal(1, page.GetProperty("page").GetInt32());
    }

    [Fact]
    public async Task Search_matches_a_name()
    {
        using var client = await CreateAdminClientAsync();

        var page = await ReadPageAsync(client, "/api/User/all?search=Jane");

        Assert.Equal(1, page.GetProperty("totalCount").GetInt32());
        Assert.Equal("Jane", page.GetProperty("items")[0].GetProperty("firstName").GetString());
    }

    [Fact]
    public async Task Search_matches_an_email()
    {
        using var client = await CreateAdminClientAsync();

        var page = await ReadPageAsync(client, "/api/User/all?search=manager@example.com");

        Assert.Equal(1, page.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task Search_with_no_match_is_an_empty_page_not_an_error()
    {
        using var client = await CreateAdminClientAsync();

        var page = await ReadPageAsync(client, "/api/User/all?search=nobody-by-that-name");

        Assert.Equal(0, page.GetProperty("totalCount").GetInt32());
        Assert.Equal(0, page.GetProperty("items").GetArrayLength());
    }

    [Fact]
    public async Task The_stats_endpoint_counts_users_and_roles()
    {
        using var client = await CreateAdminClientAsync();

        var stats = await ReadAsync<JsonElement>(await client.GetAsync("/api/User/stats"));

        var totalUsers = stats.GetProperty("totalUsers").GetInt32();

        // Four are seeded; other tests in this class add and deactivate people,
        // and they share a database, so the counts are bounded rather than pinned.
        Assert.True(totalUsers >= 4);
        Assert.Equal(1, stats.GetProperty("adminCount").GetInt32());
        Assert.Equal(1, stats.GetProperty("managerCount").GetInt32());
        Assert.InRange(stats.GetProperty("activeUsers").GetInt32(), 1, totalUsers);
    }

    [Fact]
    public async Task Deactivating_a_user_shows_up_in_the_stats()
    {
        using var admin = await CreateAdminClientAsync();

        var before = await ReadAsync<JsonElement>(await admin.GetAsync("/api/User/stats"));

        // Only the field being changed: the rest of the account is left alone.
        var deactivate = await admin.PutAsJsonAsync($"/api/User/{OtherRegularUserId}", new
        {
            isActive = false
        });
        deactivate.EnsureSuccessStatusCode();

        var after = await ReadAsync<JsonElement>(await admin.GetAsync("/api/User/stats"));

        // Deactivation is a soft delete: the user still counts in the total.
        Assert.Equal(before.GetProperty("totalUsers").GetInt32(), after.GetProperty("totalUsers").GetInt32());
        Assert.Equal(before.GetProperty("activeUsers").GetInt32() - 1, after.GetProperty("activeUsers").GetInt32());
    }

    [Fact]
    public async Task An_update_that_omits_a_field_does_not_decide_it()
    {
        using var admin = await CreateAdminClientAsync();

        var before = await FindUserAsync(admin, RegularUserId);
        Assert.True(before.GetProperty("isActive").GetBoolean());
        var rolesBefore = before.GetProperty("role").GetArrayLength();

        // Only the department: isActive and roleId are absent. They used to
        // default to false and 0, which switched the account off and assigned it
        // a role that does not exist.
        (await admin.PutAsJsonAsync($"/api/User/{RegularUserId}", new
        {
            departmentID = 2
        })).EnsureSuccessStatusCode();

        var after = await FindUserAsync(admin, RegularUserId);

        Assert.True(after.GetProperty("isActive").GetBoolean());
        Assert.Equal(rolesBefore, after.GetProperty("role").GetArrayLength());
    }

    [Fact]
    public async Task Search_ignores_case_and_Turkish_letters()
    {
        using var admin = await CreateAdminClientAsync();

        (await admin.PostAsJsonAsync("/api/User/create", new
        {
            firstName = "Şule",
            lastName = "Çağrı",
            emailAddress = "sule.cagri@example.com",
            password = "sulecagri123",
            roleId = 3,
            departmentID = 1
        })).EnsureSuccessStatusCode();

        // One user, every spelling someone might reach for - including an
        // English keyboard with no Turkish letters on it.
        string[] terms = ["şule", "ŞULE", "sule", "SULE", "çağrı", "cagri", "CAGRI"];

        foreach (var term in terms)
        {
            var page = await ReadPageAsync(admin, $"/api/User/all?search={Uri.EscapeDataString(term)}");

            Assert.Equal(1, page.GetProperty("totalCount").GetInt32());
            Assert.Equal("Şule", page.GetProperty("items")[0].GetProperty("firstName").GetString());
        }
    }

    [Fact]
    public async Task Search_still_matches_a_department_name()
    {
        using var admin = await CreateAdminClientAsync();

        var page = await ReadPageAsync(admin, "/api/User/all?search=engineering");

        // Two seeded users sit in Engineering.
        Assert.Equal(2, page.GetProperty("totalCount").GetInt32());
    }

    private async Task<JsonElement> FindUserAsync(HttpClient client, int userId)
    {
        var page = await ReadPageAsync(client, "/api/User/all?pageSize=100");

        return page.GetProperty("items").EnumerateArray()
            .First(u => u.GetProperty("id").GetInt32() == userId);
    }

    private async Task<JsonElement> ReadPageAsync(HttpClient client, string url)
    {
        var response = await client.GetAsync(url);
        response.EnsureSuccessStatusCode();

        // The listing goes through HandleResult, so the page sits under "data".
        return (await ReadAsync<JsonElement>(response)).GetProperty("data");
    }

    private static List<int> IdsOf(JsonElement page) =>
        [.. page.GetProperty("items").EnumerateArray().Select(u => u.GetProperty("id").GetInt32())];
}
