using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using OkrManagement.Common.Measures;

namespace OkrManagement.Tests;

/// <summary>
/// A key result can be measured in its own unit: a start, a target and the
/// value today. Progress is then worked out, never typed in. One without a
/// target stays a plain percentage, as they all were before.
/// </summary>
public class MeasuredKeyResultTests : ApiTestBase
{
    public MeasuredKeyResultTests(OkrApiFactory factory) : base(factory)
    {
    }

    [Theory]
    [InlineData(0, 50, 0, 0)]
    [InlineData(0, 50, 15, 30)]
    [InlineData(0, 50, 50, 100)]
    [InlineData(0, 50, 80, 100)]    // past the target is still all of it
    [InlineData(0, 50, -5, 0)]
    [InlineData(48, 24, 36, 50)]    // bringing a figure down
    [InlineData(48, 24, 60, 0)]
    [InlineData(48, 24, 20, 100)]
    [InlineData(0, 1000, 999, 99)]  // not there yet, so not 100
    [InlineData(-10, 10, 0, 50)]
    public void Progress_is_the_way_covered_from_start_to_target(int start, int target, int current, int expected)
    {
        Assert.Equal(expected, KeyResultMeasure.ProgressOf(start, target, current));
    }

    [Fact]
    public async Task Checking_in_a_value_works_out_the_progress_and_records_both()
    {
        using var client = await CreateUserClientAsync();
        var (objectiveId, id) = await CreateMeasuredAsync(client, "Response time", start: 48, target: 24, unit: " hours ");

        var created = await KeyResultAsync(client, id);
        Assert.Equal(48, created.GetProperty("startValue").GetDecimal());
        Assert.Equal(24, created.GetProperty("targetValue").GetDecimal());
        Assert.Equal(48, created.GetProperty("currentValue").GetDecimal());
        Assert.Equal("hours", created.GetProperty("unit").GetString());
        Assert.Equal(0, created.GetProperty("progress").GetInt32());

        (await client.PostAsJsonAsync($"/api/KeyResult/{id}/check-in", new { value = 31.5m, note = "New rota" }))
            .EnsureSuccessStatusCode();

        var after = await KeyResultAsync(client, id);
        Assert.Equal(31.5m, after.GetProperty("currentValue").GetDecimal());
        Assert.Equal(69, after.GetProperty("progress").GetInt32());
        Assert.Equal(69, (await ObjectiveAsync(client, objectiveId)).GetProperty("progress").GetInt32());

        var entry = Assert.Single(await HistoryAsync(client, id));
        Assert.Equal(31.5m, entry.GetProperty("value").GetDecimal());
        Assert.Equal(69, entry.GetProperty("endingRate").GetInt32());
        Assert.Equal("New rota", entry.GetProperty("content").GetString());
    }

    [Fact]
    public async Task A_measured_one_takes_no_percentage_and_a_percentage_takes_no_value()
    {
        using var client = await CreateUserClientAsync();
        var (_, measured) = await CreateMeasuredAsync(client, "Takes a value", 0, 10, null);
        var plain = await CreateKeyResultAsync(client, RegularUserId, "Takes a percentage");

        Assert.Equal(HttpStatusCode.BadRequest,
            (await client.PostAsJsonAsync($"/api/KeyResult/{measured}/check-in", new { progress = 50 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await client.PutAsJsonAsync($"/api/KeyResult/{measured}", new { progress = 50 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await client.PostAsJsonAsync($"/api/KeyResult/{plain}/check-in", new { value = 50 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await client.PostAsJsonAsync($"/api/KeyResult/{plain}/check-in", new { })).StatusCode);

        Assert.Empty(await HistoryAsync(client, measured));
        Assert.Empty(await HistoryAsync(client, plain));
    }

    [Theory]
    [InlineData("""{ "startValue": 5 }""")]                          // no target
    [InlineData("""{ "unit": "days" }""")]                           // no target
    [InlineData("""{ "startValue": 5, "targetValue": 5 }""")]        // nowhere to go
    [InlineData("""{ "targetValue": 0 }""")]                         // the start is zero
    [InlineData("""{ "targetValue": 1.23456 }""")]                   // more decimals than are kept
    [InlineData("""{ "targetValue": 12345678901234 }""")]            // too large
    [InlineData("""{ "targetValue": 5, "unit": "a unit far too long to show" }""")]
    public async Task A_measure_that_cannot_work_is_refused(string measure)
    {
        using var client = await CreateUserClientAsync();
        var plain = await CreateKeyResultAsync(client, RegularUserId, $"Refused {Guid.NewGuid():N}");
        var fields = JsonSerializer.Deserialize<Dictionary<string, object>>(measure)!;

        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsJsonAsync($"/api/KeyResult/{plain}", fields)).StatusCode);

        fields["title"] = "Refused at creation";
        fields["okrObjectiveId"] = await CreateObjectiveAsync(client, "Holds nothing");
        fields["targetDate"] = DateTime.UtcNow.AddDays(30);
        fields["createdByUserId"] = RegularUserId;

        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/KeyResult/create", fields)).StatusCode);
    }

    [Fact]
    public async Task Moving_the_target_recalculates_progress_and_says_so_in_the_history()
    {
        using var client = await CreateUserClientAsync();
        var (objectiveId, id) = await CreateMeasuredAsync(client, "Customers won", 0, 10, "customers");
        (await client.PostAsJsonAsync($"/api/KeyResult/{id}/check-in", new { value = 5 })).EnsureSuccessStatusCode();

        (await client.PutAsJsonAsync($"/api/KeyResult/{id}", new { targetValue = 20 })).EnsureSuccessStatusCode();

        var after = await KeyResultAsync(client, id);
        Assert.Equal(25, after.GetProperty("progress").GetInt32());
        Assert.Equal(5, after.GetProperty("currentValue").GetDecimal());
        Assert.Equal("customers", after.GetProperty("unit").GetString());
        Assert.Equal(25, (await ObjectiveAsync(client, objectiveId)).GetProperty("progress").GetInt32());

        var history = await HistoryAsync(client, id);
        Assert.Equal(2, history.Count);
        Assert.Equal(50, history[0].GetProperty("startingRate").GetInt32());
        Assert.Equal(25, history[0].GetProperty("endingRate").GetInt32());

        // A rename says nothing about the measure.
        (await client.PutAsJsonAsync($"/api/KeyResult/{id}", new { title = "Customers won back" })).EnsureSuccessStatusCode();
        Assert.Equal(2, (await HistoryAsync(client, id)).Count);
    }

    [Fact]
    public async Task A_percentage_can_become_measured_and_go_back_without_losing_its_progress()
    {
        using var client = await CreateUserClientAsync();
        var id = await CreateKeyResultAsync(client, RegularUserId, "Changes its mind");
        (await client.PostAsJsonAsync($"/api/KeyResult/{id}/check-in", new { progress = 40 })).EnsureSuccessStatusCode();

        (await client.PutAsJsonAsync($"/api/KeyResult/{id}", new { startValue = 100, targetValue = 200, unit = "orders" }))
            .EnsureSuccessStatusCode();

        var measured = await KeyResultAsync(client, id);
        Assert.Equal(140, measured.GetProperty("currentValue").GetDecimal());
        Assert.Equal(40, measured.GetProperty("progress").GetInt32());

        (await client.PutAsJsonAsync($"/api/KeyResult/{id}", new { isMeasured = false })).EnsureSuccessStatusCode();

        var plain = await KeyResultAsync(client, id);
        Assert.Equal(JsonValueKind.Null, plain.GetProperty("targetValue").ValueKind);
        Assert.Equal(JsonValueKind.Null, plain.GetProperty("unit").ValueKind);
        Assert.Equal(40, plain.GetProperty("progress").GetInt32());
        Assert.Single(await HistoryAsync(client, id));
    }

    [Fact]
    public async Task Carrying_over_starts_from_where_the_value_stands()
    {
        using var admin = await CreateAdminClientAsync();
        using var client = await CreateUserClientAsync();

        var from = await CreatePeriodAsync(admin, "measured-from", 2140);
        var to = await CreatePeriodAsync(admin, "measured-to", 2141);

        var objectiveId = await CreateObjectiveAsync(client, "Carried with its measure", from);
        var open = await AddMeasuredAsync(client, objectiveId, "Still open", 0, 10, "deals");
        var reached = await AddMeasuredAsync(client, objectiveId, "Reached", 0, 10, "deals");
        (await client.PostAsJsonAsync($"/api/KeyResult/{open}/check-in", new { value = 4 })).EnsureSuccessStatusCode();
        (await client.PostAsJsonAsync($"/api/KeyResult/{reached}/check-in", new { value = 12 })).EnsureSuccessStatusCode();

        (await client.PostAsJsonAsync("/api/OkrObjective/carry-over", new { fromPeriodId = from, toPeriodId = to }))
            .EnsureSuccessStatusCode();

        var copy = Assert.Single(await ObjectivesAsync(client, to));
        var keyResults = copy.GetProperty("keyResults").EnumerateArray().ToDictionary(kr => kr.GetProperty("title").GetString()!);

        Assert.All(keyResults.Values, kr =>
        {
            Assert.Equal(0, kr.GetProperty("progress").GetInt32());
            Assert.Equal(10, kr.GetProperty("targetValue").GetDecimal());
            Assert.Equal("deals", kr.GetProperty("unit").GetString());
            Assert.Equal(kr.GetProperty("startValue").GetDecimal(), kr.GetProperty("currentValue").GetDecimal());
        });
        Assert.Equal(4, keyResults["Still open"].GetProperty("startValue").GetDecimal());
        Assert.Equal(0, keyResults["Reached"].GetProperty("startValue").GetDecimal());
    }

    private static async Task<int> CreatePeriodAsync(HttpClient admin, string name, int year)
    {
        (await admin.PostAsJsonAsync("/api/Period", new
        {
            name,
            startDate = new DateTime(year, 1, 1),
            endDate = new DateTime(year, 3, 31),
            isCurrent = false
        })).EnsureSuccessStatusCode();

        return (await ReadAsync<List<JsonElement>>(await admin.GetAsync("/api/Period")))!
            .Single(p => p.GetProperty("name").GetString() == name).GetProperty("id").GetInt32();
    }

    private static async Task<(int ObjectiveId, int Id)> CreateMeasuredAsync(
        HttpClient client, string title, decimal start, decimal target, string? unit)
    {
        var objectiveId = await CreateObjectiveAsync(client, $"{title} objective");

        return (objectiveId, await AddMeasuredAsync(client, objectiveId, title, start, target, unit));
    }

    private static async Task<int> CreateObjectiveAsync(HttpClient client, string title, int? periodId = null)
    {
        (await client.PostAsJsonAsync("/api/OkrObjective/create", new
        {
            title,
            weight = 10,
            createdByUserId = RegularUserId,
            periodId
        })).EnsureSuccessStatusCode();

        return (await ObjectivesAsync(client, periodId))
            .Last(o => o.GetProperty("title").GetString() == title).GetProperty("id").GetInt32();
    }

    private static async Task<int> AddMeasuredAsync(
        HttpClient client, int objectiveId, string title, decimal start, decimal target, string? unit)
    {
        var response = await client.PostAsJsonAsync("/api/KeyResult/create", new
        {
            title,
            okrObjectiveId = objectiveId,
            targetDate = DateTime.UtcNow.AddMonths(2),
            createdByUserId = RegularUserId,
            startValue = start,
            targetValue = target,
            unit
        });
        response.EnsureSuccessStatusCode();

        return (await ReadAsync<JsonElement>(response)).GetProperty("data").GetInt32();
    }

    private static async Task<List<JsonElement>> ObjectivesAsync(HttpClient client, int? periodId = null) =>
        await ReadAsync<List<JsonElement>>(
            await client.GetAsync($"/api/OkrObjective/{RegularUserId}" + (periodId is null ? "" : $"?periodId={periodId}"))) ?? [];

    private static async Task<JsonElement> ObjectiveAsync(HttpClient client, int id) =>
        (await ObjectivesAsync(client)).Single(o => o.GetProperty("id").GetInt32() == id);

    private static async Task<JsonElement> KeyResultAsync(HttpClient client, int id) =>
        (await ObjectivesAsync(client))
            .SelectMany(o => o.GetProperty("keyResults").EnumerateArray())
            .Single(kr => kr.GetProperty("id").GetInt32() == id);

    private static async Task<List<JsonElement>> HistoryAsync(HttpClient client, int id) =>
        await ReadAsync<List<JsonElement>>(await client.GetAsync($"/api/KeyResultTransaction/{id}")) ?? [];
}
