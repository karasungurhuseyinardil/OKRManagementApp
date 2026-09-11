using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace OkrManagement.Tests;

/// <summary>
/// An objective's status history and its key results belong with its owner.
/// Changing either for someone else asks for TeamOKRs.Edit, reading the history
/// for TeamOKRs.View, and the record says who really made the change.
/// </summary>
public class ObjectiveOwnershipTests : ApiTestBase
{
    public ObjectiveOwnershipTests(OkrApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task A_stranger_cannot_change_the_status_of_someone_elses_objective()
    {
        using var owner = await CreateUserClientAsync();
        using var stranger = await CreateOtherUserClientAsync();

        var objectiveId = await CreateObjectiveAsync(owner, RegularUserId, "Not yours to cancel");

        var response = await stranger.PostAsJsonAsync("/api/OkrObjectiveTransaction", new
        {
            okrObjectiveId = objectiveId,
            content = "Cancelled on their behalf",
            updatedByUserId = OtherRegularUserId,
            statusId = 3
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(1, (await ObjectiveAsync(owner, RegularUserId, objectiveId)).GetProperty("statusId").GetInt32());
    }

    [Fact]
    public async Task The_history_records_who_made_the_change_not_who_the_body_names()
    {
        using var owner = await CreateUserClientAsync();

        var objectiveId = await CreateObjectiveAsync(owner, RegularUserId, "Finished early");

        (await owner.PostAsJsonAsync("/api/OkrObjectiveTransaction", new
        {
            okrObjectiveId = objectiveId,
            content = "Done",
            updatedByUserId = AdminUserId, // spoofed
            statusId = 2
        })).EnsureSuccessStatusCode();

        var history = await ReadAsync<JsonElement>(await owner.GetAsync($"/api/OkrObjectiveTransaction/{objectiveId}"));
        var entry = Assert.Single(history.GetProperty("okrObjectiveTransactionViewModels").EnumerateArray());

        Assert.Equal("Jane Developer", entry.GetProperty("updatedByUserFullName").GetString());
        Assert.Equal(2, (await ObjectiveAsync(owner, RegularUserId, objectiveId)).GetProperty("statusId").GetInt32());
    }

    [Fact]
    public async Task Reading_someone_elses_history_needs_TeamOKRs_View()
    {
        using var owner = await CreateUserClientAsync();
        using var stranger = await CreateOtherUserClientAsync();
        using var manager = await CreateManagerClientAsync();

        var objectiveId = await CreateObjectiveAsync(owner, RegularUserId, "Private history");

        Assert.Equal(HttpStatusCode.Forbidden,
            (await stranger.GetAsync($"/api/OkrObjectiveTransaction/{objectiveId}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await manager.GetAsync($"/api/OkrObjectiveTransaction/{objectiveId}")).StatusCode);
    }

    [Fact]
    public async Task A_closed_period_refuses_a_status_change()
    {
        using var admin = await CreateAdminClientAsync();
        using var owner = await CreateUserClientAsync();

        (await admin.PostAsJsonAsync("/api/Period", new
        {
            name = "history-closed",
            startDate = new DateTime(2120, 1, 1),
            endDate = new DateTime(2120, 3, 31),
            isCurrent = false
        })).EnsureSuccessStatusCode();

        var periods = await ReadAsync<List<JsonElement>>(await admin.GetAsync("/api/Period"));
        Assert.NotNull(periods);
        var periodId = periods.First(p => p.GetProperty("name").GetString() == "history-closed").GetProperty("id").GetInt32();

        var objectiveId = await CreateObjectiveAsync(owner, RegularUserId, "Reviewed as it was", periodId);
        (await admin.PostAsync($"/api/Period/{periodId}/close", null)).EnsureSuccessStatusCode();

        var response = await owner.PostAsJsonAsync("/api/OkrObjectiveTransaction", new
        {
            okrObjectiveId = objectiveId,
            content = "Too late",
            statusId = 3
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task An_unknown_status_is_refused()
    {
        using var owner = await CreateUserClientAsync();

        var objectiveId = await CreateObjectiveAsync(owner, RegularUserId, "No such status");

        var response = await owner.PostAsJsonAsync("/api/OkrObjectiveTransaction", new
        {
            okrObjectiveId = objectiveId,
            content = "Status nine",
            statusId = 9
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_key_result_cannot_be_added_to_someone_elses_objective()
    {
        using var owner = await CreateUserClientAsync();
        using var stranger = await CreateOtherUserClientAsync();

        var objectiveId = await CreateObjectiveAsync(owner, RegularUserId, "Would be dragged down");

        var response = await stranger.PostAsJsonAsync("/api/KeyResult/create", new
        {
            title = "Planted at zero",
            targetDate = DateTime.UtcNow.AddMonths(1),
            createdByUserId = OtherRegularUserId,
            okrObjectiveId = objectiveId
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Empty((await ObjectiveAsync(owner, RegularUserId, objectiveId)).GetProperty("keyResults").EnumerateArray());
    }

    [Fact]
    public async Task A_key_result_a_manager_adds_to_a_members_objective_belongs_to_the_member()
    {
        using var owner = await CreateUserClientAsync();
        using var manager = await CreateManagerClientAsync();

        var objectiveId = await CreateObjectiveAsync(owner, RegularUserId, "Shaped with the manager");

        var created = await manager.PostAsJsonAsync("/api/KeyResult/create", new
        {
            title = "Agreed in the one-to-one",
            targetDate = DateTime.UtcNow.AddMonths(1),
            createdByUserId = ManagerUserId,
            okrObjectiveId = objectiveId
        });
        created.EnsureSuccessStatusCode();
        var keyResultId = (await ReadAsync<JsonElement>(created)).GetProperty("data").GetInt32();

        // The member reports on it: only the key result's owner may, without
        // TeamOKRs.Edit, and the member does not hold that.
        (await owner.PutAsJsonAsync($"/api/KeyResult/{keyResultId}", new { progress = 50 })).EnsureSuccessStatusCode();

        Assert.Equal(50, (await ObjectiveAsync(owner, RegularUserId, objectiveId)).GetProperty("progress").GetDecimal());
    }

    [Fact]
    public async Task A_key_result_needs_an_objective_that_exists()
    {
        using var owner = await CreateUserClientAsync();

        var response = await owner.PostAsJsonAsync("/api/KeyResult/create", new
        {
            title = "Under nothing",
            targetDate = DateTime.UtcNow.AddMonths(1),
            createdByUserId = RegularUserId,
            okrObjectiveId = 999999
        });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static async Task<int> CreateObjectiveAsync(HttpClient client, int ownerId, string title, int? periodId = null)
    {
        (await client.PostAsJsonAsync("/api/OkrObjective/create", new
        {
            title,
            weight = 10,
            createdByUserId = ownerId,
            periodId
        })).EnsureSuccessStatusCode();

        var query = periodId is null ? "" : $"?periodId={periodId}";
        var objectives = await ReadAsync<List<JsonElement>>(await client.GetAsync($"/api/OkrObjective/{ownerId}{query}"));

        Assert.NotNull(objectives);
        return objectives.Last(o => o.GetProperty("title").GetString() == title).GetProperty("id").GetInt32();
    }

    private static async Task<JsonElement> ObjectiveAsync(HttpClient client, int ownerId, int objectiveId)
    {
        var objectives = await ReadAsync<List<JsonElement>>(await client.GetAsync($"/api/OkrObjective/{ownerId}"));

        Assert.NotNull(objectives);
        return objectives.Single(o => o.GetProperty("id").GetInt32() == objectiveId);
    }
}
