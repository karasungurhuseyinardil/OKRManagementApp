using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace OkrManagement.Tests;

/// <summary>
/// A quarter ends and the work that did not finish moves into the next one.
/// Copies start over at zero, finished objectives stay behind, and running it
/// twice does not duplicate anything.
/// </summary>
public class CarryOverTests : ApiTestBase
{
    public CarryOverTests(OkrApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Unfinished_objectives_move_with_their_key_results()
    {
        using var client = await CreateUserClientAsync();

        var (from, to) = await TwoPeriodsAsync(client, "carry-basic");

        var objectiveId = await CreateObjectiveAsync(client, "Half done", from);
        await AddKeyResultAsync(client, objectiveId, "First step", weight: 3);
        await AddKeyResultAsync(client, objectiveId, "Second step");

        var result = await CarryOverAsync(client, from, to);

        Assert.Equal(1, result.GetProperty("copiedObjectiveCount").GetInt32());
        Assert.Equal(2, result.GetProperty("copiedKeyResultCount").GetInt32());

        var carried = await FindObjectiveAsync(client, to, "Half done");

        // The copy starts over; its weights come with it.
        Assert.Equal(0, carried.GetProperty("progress").GetInt32());
        Assert.Equal(2, carried.GetProperty("keyResults").GetArrayLength());
        Assert.Contains(carried.GetProperty("keyResults").EnumerateArray(),
            kr => kr.GetProperty("title").GetString() == "First step" && kr.GetProperty("weight").GetInt32() == 3);
        Assert.All(carried.GetProperty("keyResults").EnumerateArray(),
            kr => Assert.Equal(0, kr.GetProperty("progress").GetInt32()));
    }

    [Fact]
    public async Task The_objective_it_came_from_is_left_alone()
    {
        using var client = await CreateUserClientAsync();

        var (from, to) = await TwoPeriodsAsync(client, "carry-source");

        var objectiveId = await CreateObjectiveAsync(client, "Stays put", from);
        var keyResultId = await AddKeyResultAsync(client, objectiveId, "Was half done");
        (await client.PutAsJsonAsync($"/api/KeyResult/{keyResultId}", new { progress = 50 }))
            .EnsureSuccessStatusCode();

        await CarryOverAsync(client, from, to);

        var original = await FindObjectiveAsync(client, from, "Stays put");

        // Copying is not moving: the closed quarter still reads what it read.
        Assert.Equal(50, original.GetProperty("progress").GetInt32());
    }

    [Fact]
    public async Task A_finished_objective_stays_behind()
    {
        using var client = await CreateUserClientAsync();

        var (from, to) = await TwoPeriodsAsync(client, "carry-finished");

        var objectiveId = await CreateObjectiveAsync(client, "All done", from);
        var keyResultId = await AddKeyResultAsync(client, objectiveId, "Completed");
        (await client.PutAsJsonAsync($"/api/KeyResult/{keyResultId}", new { progress = 100 }))
            .EnsureSuccessStatusCode();

        var result = await CarryOverAsync(client, from, to);

        Assert.Equal(0, result.GetProperty("copiedObjectiveCount").GetInt32());
        Assert.Equal(1, result.GetProperty("skippedObjectiveCount").GetInt32());

        var inTarget = await ObjectivesInPeriodAsync(client, to);
        Assert.DoesNotContain(inTarget, o => o.GetProperty("title").GetString() == "All done");
    }

    [Fact]
    public async Task Running_it_twice_copies_nothing_the_second_time()
    {
        using var client = await CreateUserClientAsync();

        var (from, to) = await TwoPeriodsAsync(client, "carry-twice");

        var objectiveId = await CreateObjectiveAsync(client, "Only once", from);
        await AddKeyResultAsync(client, objectiveId, "One step");

        Assert.Equal(1, (await CarryOverAsync(client, from, to)).GetProperty("copiedObjectiveCount").GetInt32());

        var second = await CarryOverAsync(client, from, to);
        Assert.Equal(0, second.GetProperty("copiedObjectiveCount").GetInt32());
        Assert.Equal(1, second.GetProperty("skippedObjectiveCount").GetInt32());

        var inTarget = await ObjectivesInPeriodAsync(client, to);
        Assert.Single(inTarget, o => o.GetProperty("title").GetString() == "Only once");
    }

    [Fact]
    public async Task Nobody_elses_objectives_come_along()
    {
        using var admin = await CreateAdminClientAsync();
        using var owner = await CreateUserClientAsync();
        using var other = await CreateOtherUserClientAsync();

        var (from, to) = await TwoPeriodsAsync(admin, "carry-others");

        await CreateObjectiveAsync(owner, "Belongs to Jane", from);

        // The other user carries over their own empty quarter.
        var result = await CarryOverAsync(other, from, to);
        Assert.Equal(0, result.GetProperty("copiedObjectiveCount").GetInt32());

        var theirs = await ObjectivesInPeriodAsync(other, to, OtherRegularUserId);
        Assert.DoesNotContain(theirs, o => o.GetProperty("title").GetString() == "Belongs to Jane");
    }

    [Fact]
    public async Task The_same_period_twice_is_refused()
    {
        using var client = await CreateUserClientAsync();

        var (from, _) = await TwoPeriodsAsync(client, "carry-same");

        var response = await client.PostAsJsonAsync("/api/OkrObjective/carry-over", new
        {
            fromPeriodId = from,
            toPeriodId = from
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_period_that_does_not_exist_is_a_404()
    {
        using var client = await CreateUserClientAsync();

        var (from, _) = await TwoPeriodsAsync(client, "carry-missing");

        var response = await client.PostAsJsonAsync("/api/OkrObjective/carry-over", new
        {
            fromPeriodId = from,
            toPeriodId = 999999
        });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    /// <summary>Two periods of this test's own, so the classes do not collide.</summary>
    private async Task<(int From, int To)> TwoPeriodsAsync(HttpClient client, string label)
    {
        using var admin = await CreateAdminClientAsync();

        foreach (var (name, year) in new[] { ($"{label}-from", 2090), ($"{label}-to", 2091) })
        {
            (await admin.PostAsJsonAsync("/api/Period", new
            {
                name,
                startDate = new DateTime(year, 1, 1),
                endDate = new DateTime(year, 3, 31),
                isCurrent = false
            })).EnsureSuccessStatusCode();
        }

        var periods = await ReadAsync<List<JsonElement>>(await client.GetAsync("/api/Period"));
        Assert.NotNull(periods);

        return (
            periods.First(p => p.GetProperty("name").GetString() == $"{label}-from").GetProperty("id").GetInt32(),
            periods.First(p => p.GetProperty("name").GetString() == $"{label}-to").GetProperty("id").GetInt32());
    }

    private static async Task<JsonElement> CarryOverAsync(HttpClient client, int from, int to)
    {
        var response = await client.PostAsJsonAsync("/api/OkrObjective/carry-over", new
        {
            fromPeriodId = from,
            toPeriodId = to
        });
        response.EnsureSuccessStatusCode();

        return (await ReadAsync<JsonElement>(response)).GetProperty("data");
    }

    private async Task<int> CreateObjectiveAsync(HttpClient client, string title, int periodId)
    {
        var response = await client.PostAsJsonAsync("/api/OkrObjective/create", new
        {
            title,
            weight = 10,
            createdByUserId = RegularUserId,
            periodId
        });
        response.EnsureSuccessStatusCode();

        return (await FindObjectiveAsync(client, periodId, title)).GetProperty("id").GetInt32();
    }

    private static async Task<int> AddKeyResultAsync(HttpClient client, int objectiveId, string title, int? weight = null)
    {
        var response = await client.PostAsJsonAsync("/api/KeyResult/create", new
        {
            title,
            targetDate = DateTime.UtcNow.AddMonths(2),
            createdByUserId = RegularUserId,
            okrObjectiveId = objectiveId,
            weight
        });
        response.EnsureSuccessStatusCode();

        return (await ReadAsync<JsonElement>(response)).GetProperty("data").GetInt32();
    }

    private async Task<List<JsonElement>> ObjectivesInPeriodAsync(HttpClient client, int periodId, int userId = RegularUserId)
    {
        var objectives = await ReadAsync<List<JsonElement>>(
            await client.GetAsync($"/api/OkrObjective/{userId}?periodId={periodId}"));

        Assert.NotNull(objectives);
        return objectives;
    }

    private async Task<JsonElement> FindObjectiveAsync(HttpClient client, int periodId, string title)
    {
        var objectives = await ObjectivesInPeriodAsync(client, periodId);

        return objectives.Last(o => o.GetProperty("title").GetString() == title);
    }
}
