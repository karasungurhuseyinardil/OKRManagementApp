using System.Net.Http.Json;
using System.Text.Json;

namespace OkrManagement.Tests;

/// <summary>
/// A key result handed to someone through an accepted suggestion follows their
/// work: their objective's progress becomes the key result's, and flows on up.
/// </summary>
public class AssignedKeyResultTests : ApiTestBase
{
    public AssignedKeyResultTests(OkrApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Accepting_starts_the_objective_where_the_key_result_stands_and_gives_it_weight()
    {
        using var manager = await CreateManagerClientAsync();
        using var receiver = await CreateUserClientAsync();

        var keyResultId = await CreateKeyResultAsync(manager, ManagerUserId, "Picked up at forty");
        (await manager.PutAsJsonAsync($"/api/KeyResult/{keyResultId}", new { progress = 40 })).EnsureSuccessStatusCode();

        var taken = await AssignAsync(manager, receiver, RegularUserId, keyResultId, "Picked up at forty");

        Assert.Equal(40, taken.GetProperty("progress").GetDecimal());
        Assert.Equal(10, taken.GetProperty("weight").GetInt32());

        // Accepting it did not knock the sender's figure back to zero.
        var keyResult = await ManagerKeyResultAsync(manager, "Picked up at forty");
        Assert.Equal(40, keyResult.GetProperty("progress").GetDecimal());
        Assert.True(keyResult.GetProperty("isProgressDerived").GetBoolean());
    }

    [Fact]
    public async Task The_assignees_progress_moves_the_key_result_and_the_objective_above_it()
    {
        using var manager = await CreateManagerClientAsync();
        using var receiver = await CreateUserClientAsync();

        var keyResultId = await CreateKeyResultAsync(manager, ManagerUserId, "Carried by the team");
        var taken = await AssignAsync(manager, receiver, RegularUserId, keyResultId, "Carried by the team");

        (await receiver.PutAsJsonAsync($"/api/OkrObjective/{taken.GetProperty("id").GetInt32()}", new { progress = 80 }))
            .EnsureSuccessStatusCode();

        Assert.Equal(80, (await ManagerKeyResultAsync(manager, "Carried by the team")).GetProperty("progress").GetDecimal());

        // The manager's objective has this one key result, so it reads the same.
        var objective = await ManagerObjectiveAsync(manager, "Carried by the team objective");
        Assert.Equal(80, objective.GetProperty("progress").GetDecimal());
    }

    [Fact]
    public async Task Everyone_who_took_it_on_counts_the_same()
    {
        using var manager = await CreateManagerClientAsync();
        using var first = await CreateUserClientAsync();
        using var second = await CreateOtherUserClientAsync();

        var keyResultId = await CreateKeyResultAsync(manager, ManagerUserId, "Split two ways");
        var one = await AssignAsync(manager, first, RegularUserId, keyResultId, "Split two ways");
        var other = await AssignAsync(manager, second, OtherRegularUserId, keyResultId, "Split two ways");

        (await first.PutAsJsonAsync($"/api/OkrObjective/{one.GetProperty("id").GetInt32()}", new { progress = 100 }))
            .EnsureSuccessStatusCode();
        (await second.PutAsJsonAsync($"/api/OkrObjective/{other.GetProperty("id").GetInt32()}", new { progress = 0 }))
            .EnsureSuccessStatusCode();

        Assert.Equal(50, (await ManagerKeyResultAsync(manager, "Split two ways")).GetProperty("progress").GetDecimal());
    }

    [Fact]
    public async Task A_value_typed_over_an_assigned_key_result_is_ignored()
    {
        using var manager = await CreateManagerClientAsync();
        using var receiver = await CreateUserClientAsync();

        var keyResultId = await CreateKeyResultAsync(manager, ManagerUserId, "Not the manager's to type");
        var taken = await AssignAsync(manager, receiver, RegularUserId, keyResultId, "Not the manager's to type");

        (await receiver.PutAsJsonAsync($"/api/OkrObjective/{taken.GetProperty("id").GetInt32()}", new { progress = 60 }))
            .EnsureSuccessStatusCode();
        (await manager.PutAsJsonAsync($"/api/KeyResult/{keyResultId}", new { progress = 5 })).EnsureSuccessStatusCode();

        Assert.Equal(60, (await ManagerKeyResultAsync(manager, "Not the manager's to type")).GetProperty("progress").GetDecimal());
    }

    [Fact]
    public async Task When_the_last_assignee_deletes_their_objective_the_key_result_is_tracked_by_hand_again()
    {
        using var manager = await CreateManagerClientAsync();
        using var receiver = await CreateUserClientAsync();

        var keyResultId = await CreateKeyResultAsync(manager, ManagerUserId, "Handed back");
        var taken = await AssignAsync(manager, receiver, RegularUserId, keyResultId, "Handed back");
        var takenId = taken.GetProperty("id").GetInt32();

        (await receiver.PutAsJsonAsync($"/api/OkrObjective/{takenId}", new { progress = 70 })).EnsureSuccessStatusCode();
        (await receiver.DeleteAsync($"/api/OkrObjective/{takenId}")).EnsureSuccessStatusCode();

        var keyResult = await ManagerKeyResultAsync(manager, "Handed back");
        Assert.False(keyResult.GetProperty("isProgressDerived").GetBoolean());
        Assert.Equal(70, keyResult.GetProperty("progress").GetDecimal());

        (await manager.PutAsJsonAsync($"/api/KeyResult/{keyResultId}", new { progress = 30 })).EnsureSuccessStatusCode();
        Assert.Equal(30, (await ManagerKeyResultAsync(manager, "Handed back")).GetProperty("progress").GetDecimal());
    }

    [Fact]
    public async Task A_key_result_in_a_closed_period_does_not_move()
    {
        using var admin = await CreateAdminClientAsync();
        using var manager = await CreateManagerClientAsync();
        using var receiver = await CreateUserClientAsync();

        (await admin.PostAsJsonAsync("/api/Period", new
        {
            name = "assigned-closed",
            startDate = new DateTime(2110, 1, 1),
            endDate = new DateTime(2110, 3, 31),
            isCurrent = false
        })).EnsureSuccessStatusCode();

        var periods = await ReadAsync<List<JsonElement>>(await admin.GetAsync("/api/Period"));
        Assert.NotNull(periods);
        var periodId = periods.First(p => p.GetProperty("name").GetString() == "assigned-closed").GetProperty("id").GetInt32();

        (await manager.PostAsJsonAsync("/api/OkrObjective/create", new
        {
            title = "Reviewed quarter",
            weight = 10,
            createdByUserId = ManagerUserId,
            periodId
        })).EnsureSuccessStatusCode();

        var objectives = await ReadAsync<List<JsonElement>>(
            await manager.GetAsync($"/api/OkrObjective/{ManagerUserId}?periodId={periodId}"));
        Assert.NotNull(objectives);
        var objectiveId = objectives.Single(o => o.GetProperty("title").GetString() == "Reviewed quarter")
            .GetProperty("id").GetInt32();

        var created = await manager.PostAsJsonAsync("/api/KeyResult/create", new
        {
            title = "Frozen at review",
            targetDate = new DateTime(2110, 3, 1),
            createdByUserId = ManagerUserId,
            okrObjectiveId = objectiveId
        });
        created.EnsureSuccessStatusCode();
        var keyResultId = (await ReadAsync<JsonElement>(created)).GetProperty("data").GetInt32();

        // The receiver's objective lands in the current period, which stays open.
        var taken = await AssignAsync(manager, receiver, RegularUserId, keyResultId, "Frozen at review");

        (await admin.PostAsync($"/api/Period/{periodId}/close", null)).EnsureSuccessStatusCode();

        (await receiver.PutAsJsonAsync($"/api/OkrObjective/{taken.GetProperty("id").GetInt32()}", new { progress = 90 }))
            .EnsureSuccessStatusCode();

        var keyResult = await ManagerKeyResultAsync(manager, "Frozen at review", periodId);
        Assert.Equal(0, keyResult.GetProperty("progress").GetDecimal());
    }

    /// <summary>Suggests the key result, has the receiver accept it, and returns their new objective.</summary>
    private static async Task<JsonElement> AssignAsync(HttpClient manager, HttpClient receiver, int receiverId, int keyResultId, string title)
    {
        (await manager.PostAsJsonAsync("/api/Suggestion/add", new
        {
            keyResultId,
            senderId = ManagerUserId,
            receiverIds = new[] { receiverId }
        })).EnsureSuccessStatusCode();

        var inbox = await ReadAsync<List<JsonElement>>(await receiver.GetAsync($"/api/Suggestion/{receiverId}"));
        Assert.NotNull(inbox);
        var suggestionId = inbox.Single(s => s.GetProperty("keyResultTitle").GetString() == title)
            .GetProperty("suggestionId").GetInt32();

        (await receiver.PostAsync($"/api/Suggestion/approve/{suggestionId}", null)).EnsureSuccessStatusCode();

        var objectives = await ReadAsync<List<JsonElement>>(await receiver.GetAsync($"/api/OkrObjective/{receiverId}"));
        Assert.NotNull(objectives);
        return objectives.Single(o => o.GetProperty("title").GetString() == title);
    }

    private static async Task<JsonElement> ManagerObjectiveAsync(HttpClient manager, string title, int? periodId = null)
    {
        var query = periodId is null ? "" : $"?periodId={periodId}";
        var objectives = await ReadAsync<List<JsonElement>>(await manager.GetAsync($"/api/OkrObjective/{ManagerUserId}{query}"));

        Assert.NotNull(objectives);
        return objectives.Single(o => o.GetProperty("title").GetString() == title);
    }

    private static async Task<JsonElement> ManagerKeyResultAsync(HttpClient manager, string title, int? periodId = null)
    {
        var query = periodId is null ? "" : $"?periodId={periodId}";
        var objectives = await ReadAsync<List<JsonElement>>(await manager.GetAsync($"/api/OkrObjective/{ManagerUserId}{query}"));

        Assert.NotNull(objectives);
        return objectives
            .SelectMany(o => o.GetProperty("keyResults").EnumerateArray())
            .Single(kr => kr.GetProperty("title").GetString() == title);
    }
}
