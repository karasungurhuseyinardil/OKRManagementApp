using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace OkrManagement.Tests;

/// <summary>
/// Every endpoint that takes a user id in the route has to check that the
/// caller is allowed to see that user's records, not just that they are signed in.
/// </summary>
public class AuthorizationTests : ApiTestBase
{
    public AuthorizationTests(OkrApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Login_with_a_wrong_password_is_rejected()
    {
        using var client = CreateClient();

        var response = await client.PostAsJsonAsync("/api/Auth/login", new
        {
            email = "user@example.com",
            password = "not-the-password"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task An_endpoint_requires_authentication_by_default()
    {
        using var client = CreateClient();

        var response = await client.GetAsync($"/api/OkrObjective/{RegularUserId}");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A_user_cannot_read_another_users_objectives()
    {
        using var client = await CreateUserClientAsync();

        var response = await client.GetAsync($"/api/OkrObjective/{AdminUserId}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task A_user_can_read_their_own_objectives()
    {
        using var client = await CreateUserClientAsync();

        var response = await client.GetAsync($"/api/OkrObjective/{RegularUserId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task An_admin_can_read_anyones_objectives()
    {
        using var client = await CreateAdminClientAsync();

        var response = await client.GetAsync($"/api/OkrObjective/{RegularUserId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task A_user_cannot_read_another_users_suggestion_inbox()
    {
        using var client = await CreateUserClientAsync();

        var response = await client.GetAsync($"/api/Suggestion/{AdminUserId}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task An_empty_suggestion_inbox_is_an_empty_list_not_a_404()
    {
        using var client = await CreateOtherUserClientAsync();

        var response = await client.GetAsync($"/api/Suggestion/{OtherRegularUserId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var inbox = await ReadAsync<List<JsonElement>>(response);
        Assert.NotNull(inbox);
        Assert.Empty(inbox);
    }

    [Fact]
    public async Task A_user_with_no_objectives_gets_an_empty_list_not_a_404()
    {
        using var client = await CreateOtherUserClientAsync();

        var response = await client.GetAsync($"/api/OkrObjective/{OtherRegularUserId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
