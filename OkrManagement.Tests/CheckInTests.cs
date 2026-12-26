using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace OkrManagement.Tests;

/// <summary>
/// A check-in moves the progress and writes the history together, and the
/// history's starting figure is the stored one, not what a client believed.
/// </summary>
public class CheckInTests : ApiTestBase
{
    public CheckInTests(OkrApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Each_check_in_moves_the_progress_and_is_recorded_from_where_it_stood()
    {
        using var client = await CreateUserClientAsync();
        var id = await CreateKeyResultAsync(client, RegularUserId, "Two check-ins");

        (await CheckInAsync(client, id, new { progress = 40, note = "Shipped the beta" })).EnsureSuccessStatusCode();
        (await CheckInAsync(client, id, new { progress = 70, note = "Two customers live" })).EnsureSuccessStatusCode();

        var history = (await HistoryAsync(client, id)).OrderBy(e => e.GetProperty("endingRate").GetInt32()).ToList();
        Assert.Equal(2, history.Count);
        Assert.Equal((0, 40, "Shipped the beta"), Entry(history[0]));
        Assert.Equal((40, 70, "Two customers live"), Entry(history[1]));
        Assert.Equal("Jane Developer", history[0].GetProperty("updatedByUserFullName").GetString());

        Assert.Equal(70, await ObjectiveProgressAsync(client, "Two check-ins objective"));
    }

    [Fact]
    public async Task Going_back_to_zero_is_a_check_in_like_any_other()
    {
        using var client = await CreateUserClientAsync();
        var id = await CreateKeyResultAsync(client, RegularUserId, "Back to zero");

        (await CheckInAsync(client, id, new { progress = 30 })).EnsureSuccessStatusCode();
        (await CheckInAsync(client, id, new { progress = 0 })).EnsureSuccessStatusCode();

        Assert.Contains(await HistoryAsync(client, id), e => Entry(e) is (30, 0, _));

        // The older endpoint, which installed apps still call, refused a zero.
        var older = await client.PostAsJsonAsync("/api/KeyResultTransaction/create",
            new { keyResultId = id, content = "Still zero", startingRate = 0, endingRate = 0 });
        Assert.Equal(HttpStatusCode.OK, older.StatusCode);
    }

    [Theory]
    [InlineData("tr", "İlerleme %0 değerinden %25 değerine güncellendi.")]
    [InlineData("en", "Progress updated from 0% to 25%.")]
    public async Task Without_a_note_the_history_says_what_moved(string language, string expected)
    {
        using var client = await CreateUserClientAsync();
        client.DefaultRequestHeaders.Add("Accept-Language", language);
        var id = await CreateKeyResultAsync(client, RegularUserId, $"No note {language}");

        (await CheckInAsync(client, id, new { progress = 25, note = " " })).EnsureSuccessStatusCode();

        Assert.Equal(expected, Entry(Assert.Single(await HistoryAsync(client, id))).Content);
    }

    [Fact]
    public async Task A_check_in_without_a_valid_progress_changes_nothing()
    {
        using var client = await CreateUserClientAsync();
        var id = await CreateKeyResultAsync(client, RegularUserId, "Refused check-in");

        Assert.Equal(HttpStatusCode.BadRequest, (await CheckInAsync(client, id, new { note = "forgot it" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await CheckInAsync(client, id, new { progress = 101 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await CheckInAsync(client, id, new { progress = 10, note = new string('x', 1001) })).StatusCode);

        Assert.Empty(await HistoryAsync(client, id));
    }

    [Fact]
    public async Task Only_someone_who_may_edit_it_can_check_in()
    {
        using var owner = await CreateUserClientAsync();
        using var stranger = await CreateOtherUserClientAsync();
        var id = await CreateKeyResultAsync(owner, RegularUserId, "Not yours");

        Assert.Equal(HttpStatusCode.Forbidden, (await CheckInAsync(stranger, id, new { progress = 50 })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await CheckInAsync(owner, 999999, new { progress = 50 })).StatusCode);
    }

    private static Task<HttpResponseMessage> CheckInAsync(HttpClient client, int id, object body) =>
        client.PostAsJsonAsync($"/api/KeyResult/{id}/check-in", body);

    private static async Task<List<JsonElement>> HistoryAsync(HttpClient client, int id) =>
        await ReadAsync<List<JsonElement>>(await client.GetAsync($"/api/KeyResultTransaction/{id}")) ?? [];

    private static (int From, int To, string? Content) Entry(JsonElement entry) =>
        (entry.GetProperty("startingRate").GetInt32(), entry.GetProperty("endingRate").GetInt32(),
            entry.GetProperty("content").GetString());

    private static async Task<int> ObjectiveProgressAsync(HttpClient client, string title)
    {
        var objectives = await ReadAsync<List<JsonElement>>(await client.GetAsync($"/api/OkrObjective/{RegularUserId}")) ?? [];
        return objectives.Single(o => o.GetProperty("title").GetString() == title).GetProperty("progress").GetInt32();
    }
}
