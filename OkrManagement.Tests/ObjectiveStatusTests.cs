using System.Net.Http.Json;
using System.Text.Json;

namespace OkrManagement.Tests;

/// <summary>
/// A cancelled objective keeps its own figure but counts towards nothing above
/// it - a company objective, a key result it was taken on from - and is not
/// carried into the next period. Reinstating it puts it back.
/// </summary>
public class ObjectiveStatusTests : ApiTestBase
{
    private const int InProgress = 1;
    private const int Completed = 2;
    private const int Cancelled = 3;

    public ObjectiveStatusTests(OkrApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Cancelling_a_department_objective_takes_it_out_of_the_company_figure_and_reinstating_it_puts_it_back()
    {
        using var admin = await CreateAdminClientAsync();
        using var manager = await CreateManagerClientAsync();

        var period = await PeriodAsync(admin, "status-rollup", 2130);
        var company = await CreateCompanyObjectiveAsync(admin, "Two halves", period);

        var done = await FileDepartmentObjectiveAsync(manager, "The half that landed", company, period);
        var dropped = await FileDepartmentObjectiveAsync(manager, "The half given up", company, period);

        (await manager.PutAsJsonAsync($"/api/OkrObjective/{done}", new { progress = 100 })).EnsureSuccessStatusCode();
        Assert.Equal(50, await CompanyProgressAsync(admin, company, period));

        await SetStatusAsync(manager, dropped, Cancelled);
        Assert.Equal(100, await CompanyProgressAsync(admin, company, period));

        await SetStatusAsync(manager, dropped, InProgress);
        Assert.Equal(50, await CompanyProgressAsync(admin, company, period));
    }

    [Fact]
    public async Task A_company_objective_whose_only_department_objective_is_cancelled_is_tracked_by_hand()
    {
        using var admin = await CreateAdminClientAsync();
        using var manager = await CreateManagerClientAsync();

        var period = await PeriodAsync(admin, "status-last", 2131);
        var company = await CreateCompanyObjectiveAsync(admin, "Nothing left under it", period);
        var only = await FileDepartmentObjectiveAsync(manager, "Given up entirely", company, period);

        await SetStatusAsync(manager, only, Cancelled);

        Assert.False((await CompanyObjectiveAsync(admin, company, period)).GetProperty("isProgressDerived").GetBoolean());

        (await admin.PutAsJsonAsync($"/api/CompanyObjective/{company}", new { progress = 30 })).EnsureSuccessStatusCode();
        Assert.Equal(30, await CompanyProgressAsync(admin, company, period));
    }

    [Fact]
    public async Task A_taker_who_cancels_stops_counting_towards_the_key_result()
    {
        using var manager = await CreateManagerClientAsync();
        using var first = await CreateUserClientAsync();
        using var second = await CreateOtherUserClientAsync();

        var keyResultId = await CreateKeyResultAsync(manager, ManagerUserId, "One of two gives up");
        var kept = await AssignAsync(manager, first, RegularUserId, keyResultId, "One of two gives up");
        var abandoned = await AssignAsync(manager, second, OtherRegularUserId, keyResultId, "One of two gives up");

        (await first.PutAsJsonAsync($"/api/OkrObjective/{kept}", new { progress = 100 })).EnsureSuccessStatusCode();
        (await second.PutAsJsonAsync($"/api/OkrObjective/{abandoned}", new { progress = 0 })).EnsureSuccessStatusCode();
        Assert.Equal(50, await ManagerKeyResultProgressAsync(manager, "One of two gives up"));

        await SetStatusAsync(second, abandoned, Cancelled);

        Assert.Equal(100, await ManagerKeyResultProgressAsync(manager, "One of two gives up"));
    }

    [Fact]
    public async Task Carry_over_leaves_cancelled_and_completed_objectives_behind()
    {
        using var admin = await CreateAdminClientAsync();
        using var user = await CreateUserClientAsync();

        var from = await PeriodAsync(admin, "status-carry-from", 2132);
        var to = await PeriodAsync(admin, "status-carry-to", 2133);

        await CreateObjectiveAsync(user, "Still going", from);
        var cancelled = await CreateObjectiveAsync(user, "Dropped this quarter", from);
        var completed = await CreateObjectiveAsync(user, "Done, short of 100", from);

        await SetStatusAsync(user, cancelled, Cancelled);
        await SetStatusAsync(user, completed, Completed);

        var response = await user.PostAsJsonAsync("/api/OkrObjective/carry-over", new { fromPeriodId = from, toPeriodId = to });
        response.EnsureSuccessStatusCode();
        var result = (await ReadAsync<JsonElement>(response)).GetProperty("data");

        Assert.Equal(1, result.GetProperty("copiedObjectiveCount").GetInt32());
        Assert.Equal(2, result.GetProperty("skippedObjectiveCount").GetInt32());
    }

    private static async Task SetStatusAsync(HttpClient client, int objectiveId, int statusId)
    {
        (await client.PostAsJsonAsync("/api/OkrObjectiveTransaction", new
        {
            okrObjectiveId = objectiveId,
            content = $"Status {statusId}",
            statusId
        })).EnsureSuccessStatusCode();
    }

    private static async Task<int> CreateObjectiveAsync(HttpClient user, string title, int periodId)
    {
        (await user.PostAsJsonAsync("/api/OkrObjective/create", new
        {
            title,
            weight = 10,
            createdByUserId = RegularUserId,
            periodId
        })).EnsureSuccessStatusCode();

        var objectives = await ReadAsync<List<JsonElement>>(
            await user.GetAsync($"/api/OkrObjective/{RegularUserId}?periodId={periodId}"));
        Assert.NotNull(objectives);
        return objectives.Single(o => o.GetProperty("title").GetString() == title).GetProperty("id").GetInt32();
    }

    private static async Task<int> FileDepartmentObjectiveAsync(HttpClient manager, string title, int companyObjectiveId, int periodId)
    {
        (await manager.PostAsJsonAsync("/api/OkrObjective/departmentObjectiveCreate", new
        {
            title,
            weight = 10,
            companyObjectiveId,
            createdByUserId = ManagerUserId,
            periodId
        })).EnsureSuccessStatusCode();

        var objectives = await ReadAsync<List<JsonElement>>(
            await manager.GetAsync($"/api/OkrObjective/{ManagerUserId}?periodId={periodId}"));
        Assert.NotNull(objectives);
        return objectives.Single(o => o.GetProperty("title").GetString() == title).GetProperty("id").GetInt32();
    }

    /// <summary>Suggests the key result, has the receiver accept it, and returns their new objective's id.</summary>
    private static async Task<int> AssignAsync(HttpClient manager, HttpClient receiver, int receiverId, int keyResultId, string title)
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
        return objectives.Single(o => o.GetProperty("title").GetString() == title).GetProperty("id").GetInt32();
    }

    private static async Task<decimal> ManagerKeyResultProgressAsync(HttpClient manager, string title)
    {
        var objectives = await ReadAsync<List<JsonElement>>(await manager.GetAsync($"/api/OkrObjective/{ManagerUserId}"));
        Assert.NotNull(objectives);

        return objectives
            .SelectMany(o => o.GetProperty("keyResults").EnumerateArray())
            .Single(kr => kr.GetProperty("title").GetString() == title)
            .GetProperty("progress").GetDecimal();
    }

    private static async Task<decimal> CompanyProgressAsync(HttpClient admin, int companyObjectiveId, int periodId) =>
        (await CompanyObjectiveAsync(admin, companyObjectiveId, periodId)).GetProperty("progress").GetDecimal();

    private static async Task<JsonElement> CompanyObjectiveAsync(HttpClient admin, int companyObjectiveId, int periodId)
    {
        var objectives = await ReadAsync<List<JsonElement>>(
            await admin.GetAsync($"/api/CompanyObjective?periodId={periodId}"));

        Assert.NotNull(objectives);
        return objectives.Single(o => o.GetProperty("id").GetInt32() == companyObjectiveId);
    }

    private static async Task<int> CreateCompanyObjectiveAsync(HttpClient admin, string title, int periodId)
    {
        (await admin.PostAsJsonAsync("/api/CompanyObjective/add", new
        {
            title,
            weight = 20,
            periodId
        })).EnsureSuccessStatusCode();

        var objectives = await ReadAsync<List<JsonElement>>(
            await admin.GetAsync($"/api/CompanyObjective?periodId={periodId}"));

        Assert.NotNull(objectives);
        return objectives.Last(o => o.GetProperty("title").GetString() == title).GetProperty("id").GetInt32();
    }

    private static async Task<int> PeriodAsync(HttpClient admin, string name, int year)
    {
        (await admin.PostAsJsonAsync("/api/Period", new
        {
            name,
            startDate = new DateTime(year, 1, 1),
            endDate = new DateTime(year, 3, 31),
            isCurrent = false
        })).EnsureSuccessStatusCode();

        var periods = await ReadAsync<List<JsonElement>>(await admin.GetAsync("/api/Period"));
        Assert.NotNull(periods);

        return periods.First(p => p.GetProperty("name").GetString() == name).GetProperty("id").GetInt32();
    }
}
