using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace OkrManagement.Tests;

/// <summary>What the API refuses to store, on creating and on editing alike.</summary>
public class InputLimitTests : ApiTestBase
{
    public InputLimitTests(OkrApiFactory factory) : base(factory)
    {
    }

    [Theory]
    [InlineData("", "Person", "limits1@example.com", "long-enough")]
    [InlineData("New", " ", "limits2@example.com", "long-enough")]
    [InlineData("New", "Person", "not-an-address", "long-enough")]
    [InlineData("New", "Person", "limits3@example.com", "short")]
    [InlineData("New", "Person", "limits4@example.com", "")]
    public async Task An_account_needs_a_name_an_address_and_a_password(
        string firstName, string lastName, string emailAddress, string password)
    {
        using var admin = await CreateAdminClientAsync();

        var response = await admin.PostAsJsonAsync("/api/User/create",
            new { firstName, lastName, emailAddress, password, roleId = 3 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_title_that_can_be_created_can_also_be_saved_again()
    {
        using var client = await CreateUserClientAsync();
        var longest = new string('a', 300);

        (await client.PostAsJsonAsync("/api/OkrObjective/create",
            new { title = longest, weight = 10, createdByUserId = RegularUserId })).EnsureSuccessStatusCode();

        var objectives = await ReadAsync<List<JsonElement>>(await client.GetAsync($"/api/OkrObjective/{RegularUserId}")) ?? [];
        var id = objectives.Single(o => o.GetProperty("title").GetString() == longest).GetProperty("id").GetInt32();

        Assert.Equal(HttpStatusCode.OK,
            (await client.PutAsJsonAsync($"/api/OkrObjective/{id}", new { title = longest, weight = 20 })).StatusCode);
    }

    [Fact]
    public async Task A_title_the_database_cannot_hold_is_refused_instead_of_failing()
    {
        using var client = await CreateUserClientAsync();
        using var admin = await CreateAdminClientAsync();
        var tooLong = new string('a', 301);

        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/OkrObjective/create",
            new { title = tooLong, weight = 10, createdByUserId = RegularUserId })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/CompanyObjective/add",
            new { title = tooLong, weight = 10 })).StatusCode);
    }
}
