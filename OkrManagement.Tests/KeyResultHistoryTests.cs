using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace OkrManagement.Tests;

/// <summary>
/// Progress history belongs to the key result's owner, and every entry records
/// who actually made the change.
/// </summary>
public class KeyResultHistoryTests : ApiTestBase
{
    public KeyResultHistoryTests(OkrApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task History_of_a_missing_key_result_is_a_404()
    {
        using var client = await CreateUserClientAsync();

        var response = await client.GetAsync("/api/KeyResultTransaction/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task A_key_result_with_no_check_ins_has_an_empty_history()
    {
        using var client = await CreateUserClientAsync();

        var keyResultId = await CreateKeyResultAsync(client, RegularUserId, "No check-ins yet");

        var entries = await ReadAsync<List<JsonElement>>(
            await client.GetAsync($"/api/KeyResultTransaction/{keyResultId}"));

        Assert.NotNull(entries);
        Assert.Empty(entries);
    }

    [Fact]
    public async Task A_check_in_is_attributed_to_the_caller_not_the_body()
    {
        using var client = await CreateUserClientAsync();

        var keyResultId = await CreateKeyResultAsync(client, RegularUserId, "Attribution check");

        var checkIn = await client.PostAsJsonAsync("/api/KeyResultTransaction/create", new
        {
            keyResultId,
            content = "Progress updated from 0% to 40%.",
            startingRate = 0,
            endingRate = 40,
            updatedByUserId = AdminUserId // spoofed
        });
        checkIn.EnsureSuccessStatusCode();

        var entries = await ReadAsync<List<JsonElement>>(
            await client.GetAsync($"/api/KeyResultTransaction/{keyResultId}"));

        Assert.NotNull(entries);
        var entry = Assert.Single(entries);
        Assert.Equal("Jane Developer", entry.GetProperty("updatedByUserFullName").GetString());
        Assert.Equal(0, entry.GetProperty("startingRate").GetInt32());
        Assert.Equal(40, entry.GetProperty("endingRate").GetInt32());
    }

    [Fact]
    public async Task A_stranger_can_neither_read_nor_write_someone_elses_history()
    {
        using var owner = await CreateUserClientAsync();
        using var stranger = await CreateOtherUserClientAsync();

        var keyResultId = await CreateKeyResultAsync(owner, RegularUserId, "Private history");

        var read = await stranger.GetAsync($"/api/KeyResultTransaction/{keyResultId}");
        Assert.Equal(HttpStatusCode.Forbidden, read.StatusCode);

        var write = await stranger.PostAsJsonAsync("/api/KeyResultTransaction/create", new
        {
            keyResultId,
            content = "Not mine to touch.",
            startingRate = 0,
            endingRate = 100
        });
        Assert.Equal(HttpStatusCode.Forbidden, write.StatusCode);
    }

    [Fact]
    public async Task An_admin_can_read_anyones_history()
    {
        using var owner = await CreateUserClientAsync();
        using var admin = await CreateAdminClientAsync();

        var keyResultId = await CreateKeyResultAsync(owner, RegularUserId, "Elevated read");

        var response = await admin.GetAsync($"/api/KeyResultTransaction/{keyResultId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
