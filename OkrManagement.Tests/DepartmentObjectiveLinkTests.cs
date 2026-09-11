using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace OkrManagement.Tests;

/// <summary>
/// A department objective counts towards one company objective, in its own
/// cycle. The link can be made when the objective is filed or afterwards - which
/// is how a carried copy that found no counterpart gets one.
/// </summary>
public class DepartmentObjectiveLinkTests : ApiTestBase
{
    public DepartmentObjectiveLinkTests(OkrApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task A_carried_copy_left_unlinked_can_be_linked_afterwards()
    {
        using var admin = await CreateAdminClientAsync();
        using var manager = await CreateManagerClientAsync();

        var from = await PeriodAsync(admin, "link-late-from", 2080);
        var to = await PeriodAsync(admin, "link-late-to", 2081);

        var original = await CreateCompanyObjectiveAsync(admin, "Renamed next quarter", from);
        await FileDepartmentObjectiveAsync(manager, "Carried without a home", original, from);

        // The company objective is not carried, so the copy lands unlinked.
        (await manager.PostAsJsonAsync("/api/OkrObjective/carry-over", new
        {
            fromPeriodId = from,
            toPeriodId = to
        })).EnsureSuccessStatusCode();

        var copy = await ManagerObjectiveAsync(manager, "Carried without a home", to);
        Assert.Equal(JsonValueKind.Null, copy.GetProperty("companyObjectiveId").ValueKind);

        var counterpart = await CreateCompanyObjectiveAsync(admin, "Its new name", to);

        var response = await manager.PutAsJsonAsync(
            $"/api/OkrObjective/departmentObjectivePut/{copy.GetProperty("id").GetInt32()}", new
            {
                title = "Carried without a home",
                weight = 10,
                statusId = 1,
                companyObjectiveId = counterpart
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var linked = await ManagerObjectiveAsync(manager, "Carried without a home", to);
        Assert.Equal(counterpart, linked.GetProperty("companyObjectiveId").GetInt32());
        Assert.Equal("Its new name", linked.GetProperty("companyObjectiveTitle").GetString());
    }

    [Fact]
    public async Task A_department_objective_cannot_be_filed_under_another_periods_company_objective()
    {
        using var admin = await CreateAdminClientAsync();
        using var manager = await CreateManagerClientAsync();

        var here = await PeriodAsync(admin, "link-file-here", 2082);
        var elsewhere = await PeriodAsync(admin, "link-file-elsewhere", 2083);

        var companyObjectiveId = await CreateCompanyObjectiveAsync(admin, "Belongs to another quarter", elsewhere);

        var response = await manager.PostAsJsonAsync("/api/OkrObjective/departmentObjectiveCreate", new
        {
            title = "Would move the wrong number",
            weight = 10,
            companyObjectiveId,
            createdByUserId = ManagerUserId,
            periodId = here
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var objectives = await ReadAsync<List<JsonElement>>(
            await manager.GetAsync($"/api/OkrObjective/{ManagerUserId}?periodId={here}"));
        Assert.NotNull(objectives);
        Assert.DoesNotContain(objectives, o => o.GetProperty("title").GetString() == "Would move the wrong number");
    }

    [Fact]
    public async Task A_department_objective_cannot_be_moved_to_another_periods_company_objective()
    {
        using var admin = await CreateAdminClientAsync();
        using var manager = await CreateManagerClientAsync();

        var here = await PeriodAsync(admin, "link-move-here", 2084);
        var elsewhere = await PeriodAsync(admin, "link-move-elsewhere", 2085);

        var home = await CreateCompanyObjectiveAsync(admin, "Home this quarter", here);
        var away = await CreateCompanyObjectiveAsync(admin, "Away next quarter", elsewhere);

        await FileDepartmentObjectiveAsync(manager, "Stays where it is", home, here);
        var objective = await ManagerObjectiveAsync(manager, "Stays where it is", here);

        var response = await manager.PutAsJsonAsync(
            $"/api/OkrObjective/departmentObjectivePut/{objective.GetProperty("id").GetInt32()}", new
            {
                title = "Stays where it is",
                weight = 10,
                statusId = 1,
                companyObjectiveId = away
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var unchanged = await ManagerObjectiveAsync(manager, "Stays where it is", here);
        Assert.Equal(home, unchanged.GetProperty("companyObjectiveId").GetInt32());
    }

    [Fact]
    public async Task An_unknown_company_objective_answers_404()
    {
        using var manager = await CreateManagerClientAsync();

        var response = await manager.PostAsJsonAsync("/api/OkrObjective/departmentObjectiveCreate", new
        {
            title = "Hangs off nothing at all",
            weight = 10,
            companyObjectiveId = 999999,
            createdByUserId = ManagerUserId
        });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Moving_an_objective_moves_its_progress_to_the_new_company_objective()
    {
        using var admin = await CreateAdminClientAsync();
        using var manager = await CreateManagerClientAsync();

        var period = await PeriodAsync(admin, "link-rollup", 2086);

        var first = await CreateCompanyObjectiveAsync(admin, "First home", period);
        var second = await CreateCompanyObjectiveAsync(admin, "Second home", period);

        await FileDepartmentObjectiveAsync(manager, "Moves with its progress", first, period);
        var objectiveId = (await ManagerObjectiveAsync(manager, "Moves with its progress", period))
            .GetProperty("id").GetInt32();

        (await manager.PutAsJsonAsync($"/api/OkrObjective/{objectiveId}", new { progress = 80 }))
            .EnsureSuccessStatusCode();

        Assert.Equal(80, await CompanyProgressAsync(admin, first, period));

        (await manager.PutAsJsonAsync($"/api/OkrObjective/departmentObjectivePut/{objectiveId}", new
        {
            title = "Moves with its progress",
            weight = 10,
            statusId = 1,
            companyObjectiveId = second
        })).EnsureSuccessStatusCode();

        // The objective it joined reads it straight away.
        Assert.Equal(80, await CompanyProgressAsync(admin, second, period));

        // And the one it left no longer lists it.
        var left = await ReadAsync<JsonElement>(await admin.GetAsync($"/api/CompanyObjective/{first}"));
        Assert.DoesNotContain(left.GetProperty("okrObjectives").EnumerateArray(),
            o => o.GetProperty("title").GetString() == "Moves with its progress");
    }

    private static async Task FileDepartmentObjectiveAsync(HttpClient manager, string title, int companyObjectiveId, int periodId)
    {
        (await manager.PostAsJsonAsync("/api/OkrObjective/departmentObjectiveCreate", new
        {
            title,
            weight = 10,
            companyObjectiveId,
            createdByUserId = ManagerUserId,
            periodId
        })).EnsureSuccessStatusCode();
    }

    private static async Task<JsonElement> ManagerObjectiveAsync(HttpClient manager, string title, int periodId)
    {
        var objectives = await ReadAsync<List<JsonElement>>(
            await manager.GetAsync($"/api/OkrObjective/{ManagerUserId}?periodId={periodId}"));

        Assert.NotNull(objectives);
        return objectives.Single(o => o.GetProperty("title").GetString() == title);
    }

    private static async Task<decimal> CompanyProgressAsync(HttpClient admin, int companyObjectiveId, int periodId)
    {
        var objectives = await ReadAsync<List<JsonElement>>(
            await admin.GetAsync($"/api/CompanyObjective?periodId={periodId}"));

        Assert.NotNull(objectives);
        return objectives.Single(o => o.GetProperty("id").GetInt32() == companyObjectiveId)
            .GetProperty("progress").GetDecimal();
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
