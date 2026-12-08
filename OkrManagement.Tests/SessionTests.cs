using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace OkrManagement.Tests;

/// <summary>
/// Access tokens are short-lived and refresh tokens carry the session. A
/// refresh token is spent on use, and presenting a spent one ends every session
/// the user has.
/// </summary>
public class SessionTests : ApiTestBase
{
    public SessionTests(OkrApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Signing_in_returns_both_tokens_and_an_expiry()
    {
        var session = await SignInAsync("user@example.com", OkrApiFactory.SeedPassword);

        Assert.False(string.IsNullOrWhiteSpace(session.GetProperty("token").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(session.GetProperty("refreshToken").GetString()));
        Assert.True(session.GetProperty("accessTokenExpiresAt").GetDateTime() > DateTime.UtcNow);
    }

    [Fact]
    public async Task Refreshing_returns_a_working_access_token_and_rotates_the_refresh_token()
    {
        var session = await SignInAsync("user@example.com", OkrApiFactory.SeedPassword);
        var refreshToken = session.GetProperty("refreshToken").GetString()!;

        var refreshed = await RefreshAsync(refreshToken);

        Assert.NotEqual(refreshToken, refreshed.GetProperty("refreshToken").GetString());

        using var client = ClientWith(refreshed.GetProperty("token").GetString()!);
        var response = await client.GetAsync($"/api/OkrObjective/{RegularUserId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task A_spent_refresh_token_is_refused()
    {
        var session = await SignInAsync("user@example.com", OkrApiFactory.SeedPassword);
        var refreshToken = session.GetProperty("refreshToken").GetString()!;

        await RefreshAsync(refreshToken);

        using var client = CreateClient();
        var reuse = await client.PostAsJsonAsync("/api/Auth/refresh", new { refreshToken });

        Assert.Equal(HttpStatusCode.Unauthorized, reuse.StatusCode);
    }

    [Fact]
    public async Task Reusing_a_spent_refresh_token_ends_every_session()
    {
        // Two sessions for one user, as two browsers would be.
        var first = await SignInAsync("manager@example.com", OkrApiFactory.SeedPassword);
        var second = await SignInAsync("manager@example.com", OkrApiFactory.SeedPassword);

        var firstToken = first.GetProperty("refreshToken").GetString()!;
        var secondToken = second.GetProperty("refreshToken").GetString()!;

        var rotated = await RefreshAsync(firstToken);
        var rotatedToken = rotated.GetProperty("refreshToken").GetString()!;

        using var client = CreateClient();

        // Replaying the spent one means someone other than the owner holds it.
        var replay = await client.PostAsJsonAsync("/api/Auth/refresh", new { refreshToken = firstToken });
        Assert.Equal(HttpStatusCode.Unauthorized, replay.StatusCode);

        // So the other sessions go too, including the one just handed out.
        var otherSession = await client.PostAsJsonAsync("/api/Auth/refresh", new { refreshToken = secondToken });
        Assert.Equal(HttpStatusCode.Unauthorized, otherSession.StatusCode);

        var rotatedSession = await client.PostAsJsonAsync("/api/Auth/refresh", new { refreshToken = rotatedToken });
        Assert.Equal(HttpStatusCode.Unauthorized, rotatedSession.StatusCode);
    }

    [Fact]
    public async Task A_token_that_was_never_issued_is_refused()
    {
        using var client = CreateClient();

        var response = await client.PostAsJsonAsync("/api/Auth/refresh", new
        {
            refreshToken = "not-a-token-this-server-ever-issued"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Signing_out_ends_the_session()
    {
        var session = await SignInAsync("test@example.com", OkrApiFactory.SeedPassword);
        var refreshToken = session.GetProperty("refreshToken").GetString()!;

        using var client = CreateClient();

        var logout = await client.PostAsJsonAsync("/api/Auth/logout", new { refreshToken });
        Assert.Equal(HttpStatusCode.OK, logout.StatusCode);

        var afterLogout = await client.PostAsJsonAsync("/api/Auth/refresh", new { refreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, afterLogout.StatusCode);
    }

    [Fact]
    public async Task Signing_out_without_a_token_is_not_an_error()
    {
        using var client = CreateClient();

        var response = await client.PostAsJsonAsync("/api/Auth/logout", new { refreshToken = "" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Changing_the_password_also_ends_the_refresh_tokens()
    {
        var session = await SignInAsync("admin@example.com", OkrApiFactory.SeedPassword);
        var refreshToken = session.GetProperty("refreshToken").GetString()!;

        using var client = ClientWith(session.GetProperty("token").GetString()!);

        (await client.PostAsJsonAsync("/api/Auth/change-password", new
        {
            currentPassword = OkrApiFactory.SeedPassword,
            newPassword = "a-longer-admin-password"
        })).EnsureSuccessStatusCode();

        using var anonymous = CreateClient();

        // Otherwise the refresh token would quietly mint access tokens the
        // password change was supposed to have revoked.
        var afterChange = await anonymous.PostAsJsonAsync("/api/Auth/refresh", new { refreshToken });

        Assert.Equal(HttpStatusCode.Unauthorized, afterChange.StatusCode);
    }

    private async Task<JsonElement> SignInAsync(string email, string password)
    {
        using var client = CreateClient();

        var response = await client.PostAsJsonAsync("/api/Auth/login", new { email, password });
        response.EnsureSuccessStatusCode();

        return await ReadAsync<JsonElement>(response);
    }

    private async Task<JsonElement> RefreshAsync(string refreshToken)
    {
        using var client = CreateClient();

        var response = await client.PostAsJsonAsync("/api/Auth/refresh", new { refreshToken });
        response.EnsureSuccessStatusCode();

        return await ReadAsync<JsonElement>(response);
    }

    private HttpClient ClientWith(string accessToken)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client;
    }
}
