using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace OkrManagement.Tests;

/// <summary>
/// Progress flows upward from key results to their objective. A level with
/// nothing beneath it keeps whatever was entered by hand.
/// </summary>
public class ProgressRollupTests : ApiTestBase
{
    public ProgressRollupTests(OkrApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task An_objective_progress_is_the_average_of_its_key_results()
    {
        using var client = await CreateUserClientAsync();

        var objectiveId = await CreateObjectiveAsync(client, "Rollup average");
        var first = await AddKeyResultAsync(client, objectiveId, "First");
        var second = await AddKeyResultAsync(client, objectiveId, "Second");

        await SetProgressAsync(client, first, 100);
        await SetProgressAsync(client, second, 40);

        Assert.Equal(70, await ReadObjectiveProgressAsync(client, objectiveId));
    }

    [Fact]
    public async Task Adding_a_key_result_pulls_the_objective_progress_down()
    {
        using var client = await CreateUserClientAsync();

        var objectiveId = await CreateObjectiveAsync(client, "Rollup on add");
        var first = await AddKeyResultAsync(client, objectiveId, "Only one");
        await SetProgressAsync(client, first, 100);

        Assert.Equal(100, await ReadObjectiveProgressAsync(client, objectiveId));

        await AddKeyResultAsync(client, objectiveId, "A second, untouched");

        Assert.Equal(50, await ReadObjectiveProgressAsync(client, objectiveId));
    }

    [Fact]
    public async Task Deleting_a_key_result_recomputes_the_objective()
    {
        using var client = await CreateUserClientAsync();

        var objectiveId = await CreateObjectiveAsync(client, "Rollup on delete");
        var first = await AddKeyResultAsync(client, objectiveId, "Done");
        var second = await AddKeyResultAsync(client, objectiveId, "Not started");

        await SetProgressAsync(client, first, 100);
        Assert.Equal(50, await ReadObjectiveProgressAsync(client, objectiveId));

        (await client.DeleteAsync($"/api/KeyResult/{second}")).EnsureSuccessStatusCode();

        Assert.Equal(100, await ReadObjectiveProgressAsync(client, objectiveId));
    }

    [Fact]
    public async Task Progress_sent_for_an_objective_with_key_results_is_ignored()
    {
        using var client = await CreateUserClientAsync();

        var objectiveId = await CreateObjectiveAsync(client, "Derived beats manual");
        var keyResultId = await AddKeyResultAsync(client, objectiveId, "Half done");
        await SetProgressAsync(client, keyResultId, 50);

        var manual = await client.PutAsJsonAsync($"/api/OkrObjective/{objectiveId}", new { progress = 99 });
        manual.EnsureSuccessStatusCode();

        Assert.Equal(50, await ReadObjectiveProgressAsync(client, objectiveId));
    }

    [Fact]
    public async Task Progress_is_kept_by_hand_while_an_objective_has_no_key_results()
    {
        using var client = await CreateUserClientAsync();

        var objectiveId = await CreateObjectiveAsync(client, "Manual is fine");

        var manual = await client.PutAsJsonAsync($"/api/OkrObjective/{objectiveId}", new { progress = 42 });
        manual.EnsureSuccessStatusCode();

        Assert.Equal(42, await ReadObjectiveProgressAsync(client, objectiveId));
    }

    [Fact]
    public async Task Updating_only_the_progress_leaves_the_title_alone()
    {
        using var client = await CreateUserClientAsync();

        var objectiveId = await CreateObjectiveAsync(client, "Title preserved");
        var keyResultId = await AddKeyResultAsync(client, objectiveId, "Keeps its name");

        await SetProgressAsync(client, keyResultId, 30);

        var keyResult = await FindKeyResultAsync(client, objectiveId, keyResultId);
        Assert.Equal("Keeps its name", keyResult.GetProperty("title").GetString());
        Assert.Equal(30, keyResult.GetProperty("progress").GetInt32());
    }

    [Fact]
    public async Task Key_results_count_towards_the_objective_by_their_weight()
    {
        using var client = await CreateUserClientAsync();

        var objectiveId = await CreateObjectiveAsync(client, "Weighted rollup");

        // One key result carries three times what the other does.
        var heavy = await AddKeyResultAsync(client, objectiveId, "Carries most of it", weight: 3);
        var light = await AddKeyResultAsync(client, objectiveId, "Carries the rest", weight: 1);

        await SetProgressAsync(client, heavy, 100);
        await SetProgressAsync(client, light, 0);

        // (100*3 + 0*1) / 4
        Assert.Equal(75, await ReadObjectiveProgressAsync(client, objectiveId));
    }

    [Fact]
    public async Task Changing_a_weight_recomputes_the_objective()
    {
        using var client = await CreateUserClientAsync();

        var objectiveId = await CreateObjectiveAsync(client, "Reweighted");

        var first = await AddKeyResultAsync(client, objectiveId, "Done", weight: 1);
        var second = await AddKeyResultAsync(client, objectiveId, "Not started", weight: 1);

        await SetProgressAsync(client, first, 100);
        Assert.Equal(50, await ReadObjectiveProgressAsync(client, objectiveId));

        // Nothing about progress changed; only what each key result is worth.
        (await client.PutAsJsonAsync($"/api/KeyResult/{second}", new { weight = 3 }))
            .EnsureSuccessStatusCode();

        // (100*1 + 0*3) / 4
        Assert.Equal(25, await ReadObjectiveProgressAsync(client, objectiveId));
    }

    [Fact]
    public async Task A_key_result_without_a_weight_counts_the_same_as_its_siblings()
    {
        using var client = await CreateUserClientAsync();

        var objectiveId = await CreateObjectiveAsync(client, "No weights given");

        var first = await AddKeyResultAsync(client, objectiveId, "First one");
        await AddKeyResultAsync(client, objectiveId, "Second one");

        await SetProgressAsync(client, first, 100);

        // Unweighted key results still average plainly, as they did before
        // weights existed.
        Assert.Equal(50, await ReadObjectiveProgressAsync(client, objectiveId));
    }

    [Fact]
    public async Task A_weight_outside_the_allowed_range_is_refused()
    {
        using var client = await CreateUserClientAsync();

        var objectiveId = await CreateObjectiveAsync(client, "Bad weight");

        var response = await client.PostAsJsonAsync("/api/KeyResult/create", new
        {
            title = "Weighs nothing",
            targetDate = DateTime.UtcNow.AddMonths(2),
            createdByUserId = RegularUserId,
            okrObjectiveId = objectiveId,
            weight = 0
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_key_result_change_reaches_the_company_objective_above_it()
    {
        using var admin = await CreateAdminClientAsync();

        // The seeded data links department objectives to company objectives, which
        // is the only way those links exist today. The detail endpoint lists the
        // linked objectives but not their key results, so those come from the
        // owner's objective list.
        var detail = await ReadAsync<JsonElement>(await admin.GetAsync("/api/CompanyObjective/2"));

        var linkedIds = detail.GetProperty("okrObjectives").EnumerateArray()
            .Select(o => o.GetProperty("id").GetInt32())
            .ToHashSet();

        var adminObjectives = await ReadAsync<List<JsonElement>>(
            await admin.GetAsync($"/api/OkrObjective/{AdminUserId}"));
        Assert.NotNull(adminObjectives);

        var keyResultId = adminObjectives
            .Where(o => linkedIds.Contains(o.GetProperty("id").GetInt32()))
            .SelectMany(o => o.GetProperty("keyResults").EnumerateArray())
            .First()
            .GetProperty("id").GetInt32();

        var before = await ReadCompanyProgressAsync(admin, 2);

        await SetProgressAsync(admin, keyResultId, 100);

        var after = await ReadCompanyProgressAsync(admin, 2);

        Assert.NotEqual(before, after);
    }

    [Fact]
    public async Task A_company_objective_with_department_objectives_reports_its_progress_as_derived()
    {
        using var admin = await CreateAdminClientAsync();

        var objectives = await ReadAsync<List<JsonElement>>(await admin.GetAsync("/api/CompanyObjective"));

        Assert.NotNull(objectives);
        Assert.True(objectives.First(o => o.GetProperty("id").GetInt32() == 2)
            .GetProperty("isProgressDerived").GetBoolean());
    }

    private async Task<decimal> ReadCompanyProgressAsync(HttpClient client, int companyObjectiveId)
    {
        var objectives = await ReadAsync<List<JsonElement>>(await client.GetAsync("/api/CompanyObjective"));

        Assert.NotNull(objectives);
        return objectives.First(o => o.GetProperty("id").GetInt32() == companyObjectiveId)
            .GetProperty("progress").GetDecimal();
    }

    private async Task<int> CreateObjectiveAsync(HttpClient client, string title)
    {
        var response = await client.PostAsJsonAsync("/api/OkrObjective/create", new
        {
            title,
            weight = 10,
            createdByUserId = RegularUserId
        });
        response.EnsureSuccessStatusCode();

        var objectives = await ReadAsync<List<JsonElement>>(
            await client.GetAsync($"/api/OkrObjective/{RegularUserId}"));

        Assert.NotNull(objectives);
        return objectives.Last(o => o.GetProperty("title").GetString() == title).GetProperty("id").GetInt32();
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

    private static async Task SetProgressAsync(HttpClient client, int keyResultId, int progress)
    {
        var response = await client.PutAsJsonAsync($"/api/KeyResult/{keyResultId}", new { progress });
        response.EnsureSuccessStatusCode();
    }

    private async Task<int> ReadObjectiveProgressAsync(HttpClient client, int objectiveId)
    {
        var objectives = await ReadAsync<List<JsonElement>>(
            await client.GetAsync($"/api/OkrObjective/{RegularUserId}"));

        Assert.NotNull(objectives);
        return objectives.First(o => o.GetProperty("id").GetInt32() == objectiveId)
            .GetProperty("progress").GetInt32();
    }

    private async Task<JsonElement> FindKeyResultAsync(HttpClient client, int objectiveId, int keyResultId)
    {
        var objectives = await ReadAsync<List<JsonElement>>(
            await client.GetAsync($"/api/OkrObjective/{RegularUserId}"));

        Assert.NotNull(objectives);
        return objectives.First(o => o.GetProperty("id").GetInt32() == objectiveId)
            .GetProperty("keyResults")
            .EnumerateArray()
            .First(kr => kr.GetProperty("id").GetInt32() == keyResultId);
    }
}
