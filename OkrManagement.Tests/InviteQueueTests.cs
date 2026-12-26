using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OkrManagement.Business.Abstract;
using OkrManagement.DataAccess.Concrete.Context;

namespace OkrManagement.Tests;

/// <summary>
/// Invitations wait in the database, not in memory: a failed send is tried
/// again later, and past the day's mail allowance the rest wait for tomorrow.
/// </summary>
public class InviteQueueTests : ApiTestBase, IClassFixture<MailCapturingApiFactory>
{
    private readonly MailCapturingApiFactory _factory;

    public InviteQueueTests(MailCapturingApiFactory factory) : base(factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task An_administrator_invites_someone_again_and_the_list_shows_it_was_sent()
    {
        using var admin = await CreateAdminClientAsync();

        var response = await admin.PostAsync($"/api/User/{OtherRegularUserId}/invite", null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        Assert.True(await WaitForAsync(() => _factory.Mail.Sent.Any(m => m.To == "test@example.com")));

        var status = await StatusAsync(admin, "test@example.com");
        Assert.Equal("sent", status);
    }

    [Fact]
    public async Task A_send_that_fails_is_kept_and_tried_again()
    {
        using var admin = await CreateAdminClientAsync();
        _factory.Mail.FailNext(1);

        await admin.PostAsync($"/api/User/{RegularUserId}/invite", null);

        // The first try fails and is put off for a couple of minutes ...
        // The attempt is counted before the e-mail goes out; the error is what marks its end.
        Assert.True(await WaitForAsync(async () => (await InviteAsync(RegularUserId))?.LastError is not null));
        var failed = await InviteAsync(RegularUserId);
        Assert.Equal(1, failed!.Attempts);
        Assert.Null(failed.SentDate);
        Assert.True(failed.NextAttemptDate > DateTime.UtcNow);
        Assert.Equal("pending", await StatusAsync(admin, "user@example.com"));

        // ... and when it falls due again, it goes out.
        await UpdateInviteAsync(RegularUserId, i => i.NextAttemptDate = DateTime.UtcNow.AddSeconds(-1));
        _factory.Services.GetRequiredService<IInviteSignal>().Notify();

        Assert.True(await WaitForAsync(async () => (await InviteAsync(RegularUserId))?.SentDate is not null));
        Assert.Contains(_factory.Mail.Sent, m => m.To == "user@example.com");
    }

    [Fact]
    public async Task A_plain_user_cannot_send_invitations()
    {
        using var user = await CreateUserClientAsync();

        var response = await user.PostAsync($"/api/User/{OtherRegularUserId}/invite", null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private async Task<OkrManagement.Entity.Concrete.UserInvite?> InviteAsync(int userId)
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<OkrManagementContext>();
        return await context.UserInvites.AsNoTracking().SingleOrDefaultAsync(i => i.UserId == userId);
    }

    private async Task UpdateInviteAsync(int userId, Action<OkrManagement.Entity.Concrete.UserInvite> change)
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<OkrManagementContext>();
        var invite = await context.UserInvites.SingleAsync(i => i.UserId == userId);
        change(invite);
        await context.SaveChangesAsync();
    }

    internal static async Task<string?> StatusAsync(HttpClient client, string email)
    {
        var page = await client.GetFromJsonAsync<JsonElement>($"/api/User/all?search={Uri.EscapeDataString(email)}");
        var user = page.GetProperty("data").GetProperty("items").EnumerateArray()
            .Single(u => u.GetProperty("emailAddress").GetString() == email);
        var status = user.GetProperty("inviteStatus");
        return status.ValueKind == JsonValueKind.Null ? null : status.GetString();
    }

    internal static Task<bool> WaitForAsync(Func<bool> condition) => WaitForAsync(() => Task.FromResult(condition()));

    internal static async Task<bool> WaitForAsync(Func<Task<bool>> condition)
    {
        for (var i = 0; i < 100; i++)
        {
            if (await condition()) return true;
            await Task.Delay(50);
        }

        return false;
    }
}

public class MailAllowanceApiFactory : MailCapturingApiFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("PasswordReset:MailsPerDay", "2");
    }
}

public class MailAllowanceTests : ApiTestBase, IClassFixture<MailAllowanceApiFactory>
{
    private readonly MailAllowanceApiFactory _factory;

    public MailAllowanceTests(MailAllowanceApiFactory factory) : base(factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Past_the_days_allowance_the_rest_wait_for_tomorrow()
    {
        using var admin = await CreateAdminClientAsync();

        foreach (var id in new[] { RegularUserId, OtherRegularUserId, ManagerUserId })
        {
            await admin.PostAsync($"/api/User/{id}/invite", null);
        }

        Assert.True(await InviteQueueTests.WaitForAsync(() => _factory.Mail.Sent.Count >= 2));

        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<OkrManagementContext>();

        OkrManagement.Entity.Concrete.UserInvite? waiting = null;
        Assert.True(await InviteQueueTests.WaitForAsync(async () =>
        {
            // An e-mail is out a moment before its invitation is marked as sent,
            // so for that moment more than one is still open.
            var open = await context.UserInvites.AsNoTracking().Where(i => i.SentDate == null).ToListAsync();
            waiting = open.Count == 1 ? open[0] : null;
            return waiting is not null && waiting.NextAttemptDate > DateTime.UtcNow.AddHours(23);
        }));

        Assert.Equal(2, _factory.Mail.Sent.Count);
        Assert.Equal(0, waiting!.Attempts);
    }
}
