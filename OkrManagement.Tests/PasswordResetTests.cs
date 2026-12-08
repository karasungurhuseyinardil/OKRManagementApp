using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace OkrManagement.Tests;

/// <summary>
/// An administrator can put an account on a temporary password. Until the user
/// replaces it, the account can do two things: change the password, and sign
/// out. These tests mutate a seeded account, so the class gets its own database
/// through its own fixture instance.
/// </summary>
public class PasswordResetTests : ApiTestBase
{
    private const string Email = "test@example.com";
    private static readonly string OriginalPassword = OkrApiFactory.SeedPassword;

    public PasswordResetTests(OkrApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task A_regular_user_cannot_reset_anyones_password()
    {
        using var client = await CreateUserClientAsync();

        var response = await client.PostAsync($"/api/User/{OtherRegularUserId}/reset-password", null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Resetting_replaces_the_password_and_forces_a_change()
    {
        using var admin = await CreateAdminClientAsync();

        var temporaryPassword = await ResetAsync(admin, OtherRegularUserId);

        Assert.False(string.IsNullOrWhiteSpace(temporaryPassword));

        using var anonymous = CreateClient();

        // The password it replaced is gone.
        var withOld = await anonymous.PostAsJsonAsync("/api/Auth/login", new
        {
            email = Email,
            password = OriginalPassword
        });
        Assert.Equal(HttpStatusCode.Unauthorized, withOld.StatusCode);

        // The temporary one works, and says what it expects next.
        var session = await SignInAsync(Email, temporaryPassword);
        Assert.True(session.GetProperty("mustChangePassword").GetBoolean());
    }

    [Fact]
    public async Task An_account_on_a_temporary_password_can_do_nothing_else()
    {
        using var admin = await CreateAdminClientAsync();

        var temporaryPassword = await ResetAsync(admin, OtherRegularUserId);
        var session = await SignInAsync(Email, temporaryPassword);

        using var client = ClientWith(session.GetProperty("token").GetString()!);

        var response = await client.GetAsync($"/api/OkrObjective/{OtherRegularUserId}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        // Refused for a reason the user can act on, not a plain denial.
        var body = await ReadAsync<JsonElement>(response);
        Assert.True(body.GetProperty("mustChangePassword").GetBoolean());
    }

    [Fact]
    public async Task Changing_the_password_lifts_the_restriction()
    {
        using var admin = await CreateAdminClientAsync();

        var temporaryPassword = await ResetAsync(admin, OtherRegularUserId);
        var session = await SignInAsync(Email, temporaryPassword);

        using var client = ClientWith(session.GetProperty("token").GetString()!);

        var change = await client.PostAsJsonAsync("/api/Auth/change-password", new
        {
            currentPassword = temporaryPassword,
            newPassword = "a-password-of-their-own"
        });
        Assert.Equal(HttpStatusCode.OK, change.StatusCode);

        // A password change revokes the tokens that came before it, so the new
        // session starts from a fresh sign-in.
        var next = await SignInAsync(Email, "a-password-of-their-own");
        Assert.False(next.GetProperty("mustChangePassword").GetBoolean());

        using var unlocked = ClientWith(next.GetProperty("token").GetString()!);
        var response = await unlocked.GetAsync($"/api/OkrObjective/{OtherRegularUserId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Resetting_ends_the_sessions_the_old_password_opened()
    {
        using var admin = await CreateAdminClientAsync();

        // Its own account: the other tests in this class reset the seeded one,
        // and this test needs to know the password it starts from.
        const string email = "session.holder@example.com";
        const string password = "sessionholder123";

        (await admin.PostAsJsonAsync("/api/User/create", new
        {
            firstName = "Session",
            lastName = "Holder",
            emailAddress = email,
            password,
            roleId = 3,
            departmentID = 1
        })).EnsureSuccessStatusCode();

        var session = await SignInAsync(email, password);
        var refreshToken = session.GetProperty("refreshToken").GetString()!;

        using var beforeReset = ClientWith(session.GetProperty("token").GetString()!);

        // Anything that needs a session works right now.
        Assert.Equal(HttpStatusCode.OK,
            (await beforeReset.GetAsync("/api/Period/current")).StatusCode);

        var page = (await ReadAsync<JsonElement>(
            await admin.GetAsync("/api/User/all?search=session.holder"))).GetProperty("data");

        var userId = page.GetProperty("items")[0].GetProperty("id").GetInt32();

        await ResetAsync(admin, userId);

        // The access token dies with the security stamp.
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await beforeReset.GetAsync("/api/Period/current")).StatusCode);

        // And the refresh token cannot mint a replacement.
        using var anonymous = CreateClient();
        var refresh = await anonymous.PostAsJsonAsync("/api/Auth/refresh", new { refreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
    }

    [Fact]
    public async Task A_reset_is_recorded_in_the_audit_log()
    {
        using var admin = await CreateAdminClientAsync();

        await ResetAsync(admin, OtherRegularUserId);

        var page = (await ReadAsync<JsonElement>(
            await admin.GetAsync("/api/AuditLog?action=PasswordReset"))).GetProperty("data");

        Assert.Contains(page.GetProperty("items").EnumerateArray(),
            e => e.GetProperty("summary").GetString()!.Contains(Email));
    }

    [Fact]
    public async Task Resetting_a_user_that_does_not_exist_is_a_404()
    {
        using var admin = await CreateAdminClientAsync();

        var response = await admin.PostAsync("/api/User/999999/reset-password", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private async Task<string> ResetAsync(HttpClient admin, int userId)
    {
        var response = await admin.PostAsync($"/api/User/{userId}/reset-password", null);
        response.EnsureSuccessStatusCode();

        // The temporary password is handed back once, in the response body.
        return (await ReadAsync<JsonElement>(response)).GetProperty("data").GetString()!;
    }

    private async Task<JsonElement> SignInAsync(string email, string password)
    {
        using var client = CreateClient();

        var response = await client.PostAsJsonAsync("/api/Auth/login", new { email, password });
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
