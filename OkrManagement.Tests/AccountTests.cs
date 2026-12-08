using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace OkrManagement.Tests;

/// <summary>
/// Changing a password must invalidate the old password and every token issued
/// before the change. These tests mutate a seeded account, so they rely on this
/// class getting its own database through its own fixture instance.
/// </summary>
public class AccountTests : ApiTestBase
{
    private const string Email = "test@example.com";
    private static readonly string OldPassword = OkrApiFactory.SeedPassword;
    private const string NewPassword = "a-much-longer-password";

    public AccountTests(OkrApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task A_wrong_current_password_is_refused()
    {
        using var client = await CreateUserClientAsync();

        var response = await client.PostAsJsonAsync("/api/Auth/change-password", new
        {
            currentPassword = "not-the-password",
            newPassword = "a-much-longer-password"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_short_new_password_fails_validation()
    {
        using var client = await CreateUserClientAsync();

        var response = await client.PostAsJsonAsync("/api/Auth/change-password", new
        {
            currentPassword = OkrApiFactory.SeedPassword,
            newPassword = "short"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Changing_the_password_revokes_the_old_password_and_existing_tokens()
    {
        var token = await LoginAsync(Email, OldPassword);

        using var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var change = await client.PostAsJsonAsync("/api/Auth/change-password", new
        {
            currentPassword = OldPassword,
            newPassword = NewPassword
        });
        Assert.Equal(HttpStatusCode.OK, change.StatusCode);

        // The token the change was made with carries the previous stamp.
        var withOldToken = await client.GetAsync($"/api/OkrObjective/{OtherRegularUserId}");
        Assert.Equal(HttpStatusCode.Unauthorized, withOldToken.StatusCode);

        using var anonymous = CreateClient();

        var withOldPassword = await anonymous.PostAsJsonAsync("/api/Auth/login", new
        {
            email = Email,
            password = OldPassword
        });
        Assert.Equal(HttpStatusCode.Unauthorized, withOldPassword.StatusCode);

        var withNewPassword = await anonymous.PostAsJsonAsync("/api/Auth/login", new
        {
            email = Email,
            password = NewPassword
        });
        Assert.Equal(HttpStatusCode.OK, withNewPassword.StatusCode);
    }
}
