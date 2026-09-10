using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace OkrManagement.Tests;

/// <summary>
/// A reviewed quarter should not change underneath the review. Closing one
/// leaves everything in it readable and reportable, and stops every write.
/// </summary>
public class PeriodClosingTests : ApiTestBase
{
    public PeriodClosingTests(OkrApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task A_regular_user_cannot_close_a_period()
    {
        using var admin = await CreateAdminClientAsync();
        using var user = await CreateUserClientAsync();

        var periodId = await CreatePeriodAsync(admin, "closing-forbidden");

        var response = await user.PostAsync($"/api/Period/{periodId}/close", null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task The_current_period_cannot_be_closed()
    {
        using var admin = await CreateAdminClientAsync();

        var current = await ReadAsync<JsonElement>(await admin.GetAsync("/api/Period/current"));

        var response = await admin.PostAsync($"/api/Period/{current.GetProperty("id").GetInt32()}/close", null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Closing_stops_every_write_to_the_work_inside_it()
    {
        using var admin = await CreateAdminClientAsync();
        using var user = await CreateUserClientAsync();

        var periodId = await CreatePeriodAsync(admin, "closing-writes");
        var objectiveId = await CreateObjectiveAsync(user, "Written before the close", periodId);
        var keyResultId = await AddKeyResultAsync(user, objectiveId);

        await CloseAsync(admin, periodId);

        // The objective itself
        Assert.Equal(HttpStatusCode.BadRequest,
            (await user.PutAsJsonAsync($"/api/OkrObjective/{objectiveId}", new { title = "Renamed" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await user.DeleteAsync($"/api/OkrObjective/{objectiveId}")).StatusCode);

        // Its key results, including the progress slider and a check-in
        Assert.Equal(HttpStatusCode.BadRequest,
            (await user.PutAsJsonAsync($"/api/KeyResult/{keyResultId}", new { progress = 80 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await user.DeleteAsync($"/api/KeyResult/{keyResultId}")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await user.PostAsJsonAsync("/api/KeyResultTransaction/create", new
            {
                keyResultId,
                content = "Sneaking a check-in in",
                startingRate = 0,
                endingRate = 40
            })).StatusCode);

        // And nothing new lands in it
        Assert.Equal(HttpStatusCode.BadRequest,
            (await user.PostAsJsonAsync("/api/OkrObjective/create", new
            {
                title = "Too late",
                weight = 10,
                createdByUserId = RegularUserId,
                periodId
            })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await user.PostAsJsonAsync("/api/KeyResult/create", new
            {
                title = "Too late",
                targetDate = DateTime.UtcNow.AddMonths(2),
                createdByUserId = RegularUserId,
                okrObjectiveId = objectiveId
            })).StatusCode);
    }

    [Fact]
    public async Task A_closed_period_still_reads_and_still_reports()
    {
        using var admin = await CreateAdminClientAsync();
        using var user = await CreateUserClientAsync();

        var periodId = await CreatePeriodAsync(admin, "closing-reads");
        await CreateObjectiveAsync(user, "Still visible", periodId);

        await CloseAsync(admin, periodId);

        var objectives = await ReadAsync<List<JsonElement>>(
            await user.GetAsync($"/api/OkrObjective/{RegularUserId}?periodId={periodId}"));
        Assert.NotNull(objectives);
        Assert.Contains(objectives, o => o.GetProperty("title").GetString() == "Still visible");

        var report = await ReadAsync<JsonElement>(await admin.GetAsync($"/api/Report/period/{periodId}"));
        Assert.Equal(1, report.GetProperty("objectiveCount").GetInt32());
    }

    [Fact]
    public async Task Work_can_still_be_carried_out_of_a_closed_period_but_not_into_one()
    {
        using var admin = await CreateAdminClientAsync();
        using var user = await CreateUserClientAsync();

        var closedId = await CreatePeriodAsync(admin, "closing-source");
        var openId = await CreatePeriodAsync(admin, "closing-target");

        await CreateObjectiveAsync(user, "Unfinished at the close", closedId);
        await CloseAsync(admin, closedId);

        // Out of the closed one: this is exactly what carry-over is for.
        var carried = await user.PostAsJsonAsync("/api/OkrObjective/carry-over", new
        {
            fromPeriodId = closedId,
            toPeriodId = openId
        });
        carried.EnsureSuccessStatusCode();

        // Into it: that would be writing to it.
        await CloseAsync(admin, openId);

        var backwards = await user.PostAsJsonAsync("/api/OkrObjective/carry-over", new
        {
            fromPeriodId = closedId,
            toPeriodId = openId
        });

        Assert.Equal(HttpStatusCode.BadRequest, backwards.StatusCode);
    }

    [Fact]
    public async Task Reopening_lets_the_work_move_again()
    {
        using var admin = await CreateAdminClientAsync();
        using var user = await CreateUserClientAsync();

        var periodId = await CreatePeriodAsync(admin, "closing-reopen");
        var objectiveId = await CreateObjectiveAsync(user, "Closed too early", periodId);

        await CloseAsync(admin, periodId);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await user.PutAsJsonAsync($"/api/OkrObjective/{objectiveId}", new { progress = 20 })).StatusCode);

        (await admin.PostAsync($"/api/Period/{periodId}/reopen", null)).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.OK,
            (await user.PutAsJsonAsync($"/api/OkrObjective/{objectiveId}", new { progress = 20 })).StatusCode);
    }

    [Fact]
    public async Task Making_a_closed_period_current_opens_it_again()
    {
        using var admin = await CreateAdminClientAsync();

        var periodId = await CreatePeriodAsync(admin, "closing-becomes-current");
        await CloseAsync(admin, periodId);

        // New objectives land in the current period; it cannot be a sealed one.
        (await admin.PostAsync($"/api/Period/{periodId}/current", null)).EnsureSuccessStatusCode();

        var period = await FindPeriodAsync(admin, "closing-becomes-current");

        Assert.True(period.GetProperty("isCurrent").GetBoolean());
        Assert.False(period.GetProperty("isClosed").GetBoolean());
    }

    [Fact]
    public async Task Closing_is_recorded_in_the_audit_log()
    {
        using var admin = await CreateAdminClientAsync();

        var periodId = await CreatePeriodAsync(admin, "closing-audited");
        await CloseAsync(admin, periodId);

        var page = (await ReadAsync<JsonElement>(
            await admin.GetAsync("/api/AuditLog?action=PeriodClosed"))).GetProperty("data");

        Assert.Contains(page.GetProperty("items").EnumerateArray(),
            e => e.GetProperty("summary").GetString()!.Contains("closing-audited"));
    }

    private static async Task CloseAsync(HttpClient admin, int periodId) =>
        (await admin.PostAsync($"/api/Period/{periodId}/close", null)).EnsureSuccessStatusCode();

    private async Task<int> CreatePeriodAsync(HttpClient admin, string name)
    {
        (await admin.PostAsJsonAsync("/api/Period", new
        {
            name,
            startDate = new DateTime(2080, 1, 1),
            endDate = new DateTime(2080, 3, 31),
            isCurrent = false
        })).EnsureSuccessStatusCode();

        return (await FindPeriodAsync(admin, name)).GetProperty("id").GetInt32();
    }

    private async Task<JsonElement> FindPeriodAsync(HttpClient client, string name)
    {
        var periods = await ReadAsync<List<JsonElement>>(await client.GetAsync("/api/Period"));
        Assert.NotNull(periods);

        return periods.First(p => p.GetProperty("name").GetString() == name);
    }

    private async Task<int> CreateObjectiveAsync(HttpClient client, string title, int periodId)
    {
        (await client.PostAsJsonAsync("/api/OkrObjective/create", new
        {
            title,
            weight = 10,
            createdByUserId = RegularUserId,
            periodId
        })).EnsureSuccessStatusCode();

        var objectives = await ReadAsync<List<JsonElement>>(
            await client.GetAsync($"/api/OkrObjective/{RegularUserId}?periodId={periodId}"));
        Assert.NotNull(objectives);

        return objectives.Last(o => o.GetProperty("title").GetString() == title).GetProperty("id").GetInt32();
    }

    private static async Task<int> AddKeyResultAsync(HttpClient client, int objectiveId)
    {
        var response = await client.PostAsJsonAsync("/api/KeyResult/create", new
        {
            title = "Something to measure",
            targetDate = DateTime.UtcNow.AddMonths(2),
            createdByUserId = RegularUserId,
            okrObjectiveId = objectiveId
        });
        response.EnsureSuccessStatusCode();

        return (await ReadAsync<JsonElement>(response)).GetProperty("data").GetInt32();
    }
}
