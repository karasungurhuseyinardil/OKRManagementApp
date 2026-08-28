using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace OkrManagement.Tests;

/// <summary>
/// Objectives belong to an OKR cycle. Anyone signed in can see the calendar,
/// only holders of the Periods permission can change it, and listing an
/// objective view by period must not leak objectives from another one.
/// </summary>
public class PeriodTests : ApiTestBase
{
    public PeriodTests(OkrApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task The_seeded_calendar_has_exactly_one_current_period()
    {
        using var client = await CreateUserClientAsync();

        var periods = await ReadAsync<List<JsonElement>>(await client.GetAsync("/api/Period"));

        Assert.NotNull(periods);
        Assert.Single(periods, p => p.GetProperty("isCurrent").GetBoolean());
    }

    [Fact]
    public async Task The_current_period_is_readable_by_anyone_signed_in()
    {
        using var client = await CreateUserClientAsync();

        var response = await client.GetAsync("/api/Period/current");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var period = await ReadAsync<JsonElement>(response);
        Assert.True(period.GetProperty("isCurrent").GetBoolean());
    }

    [Fact]
    public async Task A_regular_user_cannot_change_the_calendar()
    {
        using var client = await CreateUserClientAsync();

        var create = await client.PostAsJsonAsync("/api/Period", new
        {
            name = "should-not-exist",
            startDate = new DateTime(2030, 1, 1),
            endDate = new DateTime(2030, 3, 31),
            isCurrent = false
        });

        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
    }

    [Fact]
    public async Task The_current_period_cannot_be_deleted()
    {
        using var admin = await CreateAdminClientAsync();

        var periods = await ReadAsync<List<JsonElement>>(await admin.GetAsync("/api/Period"));
        Assert.NotNull(periods);

        var currentId = periods.First(p => p.GetProperty("isCurrent").GetBoolean()).GetProperty("id").GetInt32();

        var response = await admin.DeleteAsync($"/api/Period/{currentId}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_period_name_cannot_be_reused()
    {
        using var admin = await CreateAdminClientAsync();

        var period = new
        {
            name = "2099-Q1",
            startDate = new DateTime(2099, 1, 1),
            endDate = new DateTime(2099, 3, 31),
            isCurrent = false
        };

        (await admin.PostAsJsonAsync("/api/Period", period)).EnsureSuccessStatusCode();

        var duplicate = await admin.PostAsJsonAsync("/api/Period", period);

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }

    [Fact]
    public async Task An_objective_is_only_listed_under_the_period_it_belongs_to()
    {
        using var admin = await CreateAdminClientAsync();
        using var user = await CreateUserClientAsync();

        var create = await admin.PostAsJsonAsync("/api/Period", new
        {
            name = "2098-Q4",
            startDate = new DateTime(2098, 10, 1),
            endDate = new DateTime(2098, 12, 31),
            isCurrent = false
        });
        create.EnsureSuccessStatusCode();

        var periods = await ReadAsync<List<JsonElement>>(await admin.GetAsync("/api/Period"));
        Assert.NotNull(periods);

        var futureId = periods.First(p => p.GetProperty("name").GetString() == "2098-Q4").GetProperty("id").GetInt32();
        var currentId = periods.First(p => p.GetProperty("isCurrent").GetBoolean()).GetProperty("id").GetInt32();

        var objective = await user.PostAsJsonAsync("/api/OkrObjective/create", new
        {
            title = "Filed under a future period",
            weight = 10,
            createdByUserId = RegularUserId,
            periodId = futureId
        });
        objective.EnsureSuccessStatusCode();

        var inFuturePeriod = await ReadAsync<List<JsonElement>>(
            await user.GetAsync($"/api/OkrObjective/{RegularUserId}?periodId={futureId}"));
        Assert.NotNull(inFuturePeriod);
        Assert.Contains(inFuturePeriod, o => o.GetProperty("title").GetString() == "Filed under a future period");

        var inCurrentPeriod = await ReadAsync<List<JsonElement>>(
            await user.GetAsync($"/api/OkrObjective/{RegularUserId}?periodId={currentId}"));
        Assert.NotNull(inCurrentPeriod);
        Assert.DoesNotContain(inCurrentPeriod, o => o.GetProperty("title").GetString() == "Filed under a future period");
    }

    [Fact]
    public async Task Objectives_created_without_a_period_land_in_the_current_one()
    {
        using var user = await CreateUserClientAsync();

        var create = await user.PostAsJsonAsync("/api/OkrObjective/create", new
        {
            title = "No period given",
            weight = 10,
            createdByUserId = RegularUserId
        });
        create.EnsureSuccessStatusCode();

        var currentPeriod = await ReadAsync<JsonElement>(await user.GetAsync("/api/Period/current"));
        var currentId = currentPeriod.GetProperty("id").GetInt32();

        var objectives = await ReadAsync<List<JsonElement>>(
            await user.GetAsync($"/api/OkrObjective/{RegularUserId}?periodId={currentId}"));

        Assert.NotNull(objectives);
        Assert.Contains(objectives, o => o.GetProperty("title").GetString() == "No period given");
    }

    [Fact]
    public async Task Seeded_objectives_are_assigned_to_the_current_period()
    {
        using var user = await CreateUserClientAsync();

        var currentPeriod = await ReadAsync<JsonElement>(await user.GetAsync("/api/Period/current"));
        var currentId = currentPeriod.GetProperty("id").GetInt32();

        var objectives = await ReadAsync<List<JsonElement>>(
            await user.GetAsync($"/api/OkrObjective/{RegularUserId}?periodId={currentId}"));

        Assert.NotNull(objectives);
        Assert.NotEmpty(objectives);
    }
}
