using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OkrManagement.DataAccess.Concrete.Context;

namespace OkrManagement.Tests;

/// <summary>
/// A notification is addressed to one person: they are the only one who can
/// read it or mark it read, and the events that matter to them produce one.
/// </summary>
public class NotificationTests : ApiTestBase
{
    public NotificationTests(OkrApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Suggesting_a_key_result_notifies_the_receiver()
    {
        using var manager = await CreateManagerClientAsync();
        using var receiver = await CreateUserClientAsync();

        var keyResultId = await CreateKeyResultAsync(manager, ManagerUserId, "Notify on suggest");

        var assign = await manager.PostAsJsonAsync("/api/Suggestion/add", new
        {
            keyResultId,
            senderId = ManagerUserId,
            receiverIds = new[] { RegularUserId }
        });
        assign.EnsureSuccessStatusCode();

        var notifications = await ReadAsync<List<JsonElement>>(await receiver.GetAsync("/api/Notification"));

        Assert.NotNull(notifications);
        var notification = Assert.Single(notifications,
            n => n.GetProperty("message").GetString()!.Contains("Notify on suggest"));

        Assert.False(notification.GetProperty("isRead").GetBoolean());
        Assert.Equal("/pending-okrs", notification.GetProperty("link").GetString());
    }

    [Fact]
    public async Task Accepting_a_suggestion_notifies_the_sender()
    {
        using var manager = await CreateManagerClientAsync();
        using var receiver = await CreateUserClientAsync();

        var keyResultId = await CreateKeyResultAsync(manager, ManagerUserId, "Notify on accept");

        (await manager.PostAsJsonAsync("/api/Suggestion/add", new
        {
            keyResultId,
            senderId = ManagerUserId,
            receiverIds = new[] { RegularUserId }
        })).EnsureSuccessStatusCode();

        var inbox = await ReadAsync<List<JsonElement>>(await receiver.GetAsync($"/api/Suggestion/{RegularUserId}"));
        Assert.NotNull(inbox);

        var suggestionId = inbox
            .First(s => s.GetProperty("keyResultTitle").GetString() == "Notify on accept")
            .GetProperty("suggestionId").GetInt32();

        (await receiver.PostAsync($"/api/Suggestion/approve/{suggestionId}", null)).EnsureSuccessStatusCode();

        var notifications = await ReadAsync<List<JsonElement>>(await manager.GetAsync("/api/Notification"));

        Assert.NotNull(notifications);
        Assert.Contains(notifications, n => n.GetProperty("message").GetString()!.Contains("Notify on accept"));
    }

    [Fact]
    public async Task Nobody_sees_anyone_elses_notifications()
    {
        using var manager = await CreateManagerClientAsync();
        using var stranger = await CreateOtherUserClientAsync();

        var keyResultId = await CreateKeyResultAsync(manager, ManagerUserId, "Private to the receiver");

        (await manager.PostAsJsonAsync("/api/Suggestion/add", new
        {
            keyResultId,
            senderId = ManagerUserId,
            receiverIds = new[] { RegularUserId }
        })).EnsureSuccessStatusCode();

        var strangersNotifications = await ReadAsync<List<JsonElement>>(await stranger.GetAsync("/api/Notification"));

        Assert.NotNull(strangersNotifications);
        Assert.DoesNotContain(strangersNotifications,
            n => n.GetProperty("message").GetString()!.Contains("Private to the receiver"));
    }

    [Fact]
    public async Task A_notification_can_only_be_marked_read_by_the_person_it_is_for()
    {
        using var manager = await CreateManagerClientAsync();
        using var receiver = await CreateUserClientAsync();
        using var admin = await CreateAdminClientAsync();

        var keyResultId = await CreateKeyResultAsync(manager, ManagerUserId, "Read by owner only");

        (await manager.PostAsJsonAsync("/api/Suggestion/add", new
        {
            keyResultId,
            senderId = ManagerUserId,
            receiverIds = new[] { RegularUserId }
        })).EnsureSuccessStatusCode();

        var notifications = await ReadAsync<List<JsonElement>>(await receiver.GetAsync("/api/Notification"));
        Assert.NotNull(notifications);

        var notificationId = notifications
            .First(n => n.GetProperty("message").GetString()!.Contains("Read by owner only"))
            .GetProperty("id").GetInt32();

        // Not even an admin: the notification is addressed to one person.
        var byAdmin = await admin.PostAsync($"/api/Notification/{notificationId}/read", null);
        Assert.Equal(HttpStatusCode.Forbidden, byAdmin.StatusCode);

        var byOwner = await receiver.PostAsync($"/api/Notification/{notificationId}/read", null);
        Assert.Equal(HttpStatusCode.OK, byOwner.StatusCode);
    }

    [Fact]
    public async Task Marking_all_as_read_empties_the_unread_count()
    {
        using var manager = await CreateManagerClientAsync();
        using var receiver = await CreateUserClientAsync();

        var keyResultId = await CreateKeyResultAsync(manager, ManagerUserId, "Bulk read");

        (await manager.PostAsJsonAsync("/api/Suggestion/add", new
        {
            keyResultId,
            senderId = ManagerUserId,
            receiverIds = new[] { RegularUserId }
        })).EnsureSuccessStatusCode();

        Assert.True(await ReadUnreadCountAsync(receiver) > 0);

        (await receiver.PostAsync("/api/Notification/read-all", null)).EnsureSuccessStatusCode();

        Assert.Equal(0, await ReadUnreadCountAsync(receiver));
    }

    [Fact]
    public async Task The_due_soon_scan_files_one_notification_per_key_result()
    {
        using var admin = await CreateAdminClientAsync();
        using var owner = await CreateUserClientAsync();

        var objective = await owner.PostAsJsonAsync("/api/OkrObjective/create", new
        {
            title = "Due soon objective",
            weight = 10,
            createdByUserId = RegularUserId
        });
        objective.EnsureSuccessStatusCode();

        var objectives = await ReadAsync<List<JsonElement>>(
            await owner.GetAsync($"/api/OkrObjective/{RegularUserId}"));
        Assert.NotNull(objectives);

        var objectiveId = objectives
            .Last(o => o.GetProperty("title").GetString() == "Due soon objective")
            .GetProperty("id").GetInt32();

        (await owner.PostAsJsonAsync("/api/KeyResult/create", new
        {
            title = "Due in three days",
            targetDate = DateTime.UtcNow.AddDays(3),
            createdByUserId = RegularUserId,
            okrObjectiveId = objectiveId
        })).EnsureSuccessStatusCode();

        Assert.True(await ScanDueAsync(admin) > 0);

        // Running again must not file the same key results a second time.
        Assert.Equal(0, await ScanDueAsync(admin));

        var notifications = await ReadAsync<List<JsonElement>>(await owner.GetAsync("/api/Notification"));
        Assert.NotNull(notifications);
        Assert.Contains(notifications, n => n.GetProperty("message").GetString()!.Contains("Due in three days"));
    }

    [Fact]
    public async Task A_finished_key_result_is_not_reported_as_due()
    {
        using var admin = await CreateAdminClientAsync();
        using var owner = await CreateUserClientAsync();

        var objective = await owner.PostAsJsonAsync("/api/OkrObjective/create", new
        {
            title = "Already finished objective",
            weight = 10,
            createdByUserId = RegularUserId
        });
        objective.EnsureSuccessStatusCode();

        var objectives = await ReadAsync<List<JsonElement>>(
            await owner.GetAsync($"/api/OkrObjective/{RegularUserId}"));
        Assert.NotNull(objectives);

        var objectiveId = objectives
            .Last(o => o.GetProperty("title").GetString() == "Already finished objective")
            .GetProperty("id").GetInt32();

        var created = await owner.PostAsJsonAsync("/api/KeyResult/create", new
        {
            title = "Finished and due",
            targetDate = DateTime.UtcNow.AddDays(2),
            createdByUserId = RegularUserId,
            okrObjectiveId = objectiveId
        });
        created.EnsureSuccessStatusCode();

        var keyResultId = (await ReadAsync<JsonElement>(created)).GetProperty("data").GetInt32();

        (await owner.PutAsJsonAsync($"/api/KeyResult/{keyResultId}", new { progress = 100 }))
            .EnsureSuccessStatusCode();

        await ScanDueAsync(admin);

        var notifications = await ReadAsync<List<JsonElement>>(await owner.GetAsync("/api/Notification"));
        Assert.NotNull(notifications);
        Assert.DoesNotContain(notifications, n => n.GetProperty("message").GetString()!.Contains("Finished and due"));
    }

    [Theory]
    [InlineData("deleted")]
    [InlineData("cancelled")]
    public async Task An_objective_that_is_over_has_nothing_due(string how)
    {
        using var admin = await CreateAdminClientAsync();
        using var owner = await CreateUserClientAsync();
        var title = $"Due under a {how} one";

        (await owner.PostAsJsonAsync("/api/OkrObjective/create",
            new { title = $"A {how} objective", weight = 10, createdByUserId = RegularUserId })).EnsureSuccessStatusCode();

        var objectives = await ReadAsync<List<JsonElement>>(await owner.GetAsync($"/api/OkrObjective/{RegularUserId}")) ?? [];
        var objectiveId = objectives.Single(o => o.GetProperty("title").GetString() == $"A {how} objective")
            .GetProperty("id").GetInt32();

        var created = await owner.PostAsJsonAsync("/api/KeyResult/create", new
        {
            title,
            targetDate = DateTime.UtcNow.AddDays(3),
            createdByUserId = RegularUserId,
            okrObjectiveId = objectiveId
        });
        created.EnsureSuccessStatusCode();
        var keyResultId = (await ReadAsync<JsonElement>(created)).GetProperty("data").GetInt32();

        (how == "deleted"
            ? await owner.DeleteAsync($"/api/OkrObjective/{objectiveId}")
            : await owner.PutAsJsonAsync($"/api/OkrObjective/{objectiveId}", new { statusId = 3 })).EnsureSuccessStatusCode();

        await ScanDueAsync(admin);

        var notifications = await ReadAsync<List<JsonElement>>(await owner.GetAsync("/api/Notification")) ?? [];
        Assert.DoesNotContain(notifications, n => n.GetProperty("message").GetString()!.Contains(title));

        using var scope = Factory.Services.CreateScope();
        var keyResult = await scope.ServiceProvider.GetRequiredService<OkrManagementContext>()
            .KeyResults.SingleAsync(kr => kr.Id == keyResultId);
        Assert.Equal(how != "deleted", keyResult.IsActive);
    }

    [Fact]
    public async Task A_regular_user_cannot_trigger_the_due_soon_scan()
    {
        using var client = await CreateUserClientAsync();

        var response = await client.PostAsync("/api/Notification/scan-due", null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private async Task<int> ReadUnreadCountAsync(HttpClient client) =>
        (await ReadAsync<JsonElement>(await client.GetAsync("/api/Notification/unread-count"))).GetInt32();

    private async Task<int> ScanDueAsync(HttpClient admin)
    {
        var response = await admin.PostAsync("/api/Notification/scan-due", null);
        response.EnsureSuccessStatusCode();

        return (await ReadAsync<JsonElement>(response)).GetProperty("created").GetInt32();
    }
}
