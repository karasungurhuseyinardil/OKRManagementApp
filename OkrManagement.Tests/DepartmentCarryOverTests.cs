using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace OkrManagement.Tests;

/// <summary>
/// A department objective hangs off a company objective. Carrying one into a
/// new cycle has to find it something to hang off there, or it rolls up to
/// nothing.
/// </summary>
public class DepartmentCarryOverTests : ApiTestBase
{
    public DepartmentCarryOverTests(OkrApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Company_objectives_carry_over_on_their_own()
    {
        using var admin = await CreateAdminClientAsync();

        var (from, to) = await TwoPeriodsAsync(admin, "dept-company");
        await CreateCompanyObjectiveAsync(admin, "Grow the business", from);

        var result = await CarryCompanyObjectivesAsync(admin, from, to);

        Assert.Equal(1, result.GetProperty("copiedCount").GetInt32());

        var inTarget = await CompanyObjectivesAsync(admin, to);
        var copy = inTarget.First(o => o.GetProperty("title").GetString() == "Grow the business");

        Assert.Equal(0, copy.GetProperty("progress").GetDecimal());
    }

    [Fact]
    public async Task A_manager_without_the_permission_cannot_carry_company_objectives()
    {
        using var admin = await CreateAdminClientAsync();
        using var manager = await CreateManagerClientAsync();

        var (from, to) = await TwoPeriodsAsync(admin, "dept-forbidden");

        var response = await manager.PostAsJsonAsync("/api/CompanyObjective/carry-over", new
        {
            fromPeriodId = from,
            toPeriodId = to
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task A_carried_department_objective_reattaches_to_its_company_objective()
    {
        using var admin = await CreateAdminClientAsync();
        using var manager = await CreateManagerClientAsync();

        var (from, to) = await TwoPeriodsAsync(admin, "dept-relink");

        var companyObjectiveId = await CreateCompanyObjectiveAsync(admin, "Ship the platform", from);

        (await manager.PostAsJsonAsync("/api/OkrObjective/departmentObjectiveCreate", new
        {
            title = "Engineering share of it",
            weight = 10,
            companyObjectiveId,
            createdByUserId = ManagerUserId,
            periodId = from
        })).EnsureSuccessStatusCode();

        // The company objectives move first; there has to be something on the
        // other side to attach to.
        await CarryCompanyObjectivesAsync(admin, from, to);

        var result = await CarryObjectivesAsync(manager, from, to);

        Assert.Equal(1, result.GetProperty("copiedObjectiveCount").GetInt32());
        Assert.Equal(1, result.GetProperty("linkedToCompanyObjectiveCount").GetInt32());

        // The link is real: the copy shows up under the company objective in the
        // new cycle.
        var targetCompanyObjective = (await CompanyObjectivesAsync(admin, to))
            .First(o => o.GetProperty("title").GetString() == "Ship the platform");

        var detail = await ReadAsync<JsonElement>(
            await admin.GetAsync($"/api/CompanyObjective/{targetCompanyObjective.GetProperty("id").GetInt32()}"));

        Assert.Contains(detail.GetProperty("okrObjectives").EnumerateArray(),
            o => o.GetProperty("title").GetString() == "Engineering share of it");
    }

    [Fact]
    public async Task Without_a_counterpart_the_copy_still_moves_but_unlinked()
    {
        using var admin = await CreateAdminClientAsync();
        using var manager = await CreateManagerClientAsync();

        var (from, to) = await TwoPeriodsAsync(admin, "dept-unlinked");

        var companyObjectiveId = await CreateCompanyObjectiveAsync(admin, "Left behind", from);

        (await manager.PostAsJsonAsync("/api/OkrObjective/departmentObjectiveCreate", new
        {
            title = "Hangs off nothing now",
            weight = 10,
            companyObjectiveId,
            createdByUserId = ManagerUserId,
            periodId = from
        })).EnsureSuccessStatusCode();

        // The company objective is deliberately not carried over.
        var result = await CarryObjectivesAsync(manager, from, to);

        Assert.Equal(1, result.GetProperty("copiedObjectiveCount").GetInt32());
        Assert.Equal(0, result.GetProperty("linkedToCompanyObjectiveCount").GetInt32());

        var objectives = await ReadAsync<List<JsonElement>>(
            await manager.GetAsync($"/api/OkrObjective/{ManagerUserId}?periodId={to}"));
        Assert.NotNull(objectives);
        Assert.Contains(objectives, o => o.GetProperty("title").GetString() == "Hangs off nothing now");
    }

    [Fact]
    public async Task Company_objectives_are_not_carried_twice()
    {
        using var admin = await CreateAdminClientAsync();

        var (from, to) = await TwoPeriodsAsync(admin, "dept-twice");
        await CreateCompanyObjectiveAsync(admin, "Only one copy", from);

        Assert.Equal(1, (await CarryCompanyObjectivesAsync(admin, from, to)).GetProperty("copiedCount").GetInt32());

        var second = await CarryCompanyObjectivesAsync(admin, from, to);
        Assert.Equal(0, second.GetProperty("copiedCount").GetInt32());
        Assert.Equal(1, second.GetProperty("skippedCount").GetInt32());
    }

    [Fact]
    public async Task Company_objectives_cannot_be_carried_into_a_closed_period()
    {
        using var admin = await CreateAdminClientAsync();

        var (from, to) = await TwoPeriodsAsync(admin, "dept-closed");
        await CreateCompanyObjectiveAsync(admin, "Nowhere to go", from);

        (await admin.PostAsync($"/api/Period/{to}/close", null)).EnsureSuccessStatusCode();

        var response = await admin.PostAsJsonAsync("/api/CompanyObjective/carry-over", new
        {
            fromPeriodId = from,
            toPeriodId = to
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static async Task<JsonElement> CarryCompanyObjectivesAsync(HttpClient client, int from, int to)
    {
        var response = await client.PostAsJsonAsync("/api/CompanyObjective/carry-over", new
        {
            fromPeriodId = from,
            toPeriodId = to
        });
        response.EnsureSuccessStatusCode();

        return (await ReadAsync<JsonElement>(response)).GetProperty("data");
    }

    private static async Task<JsonElement> CarryObjectivesAsync(HttpClient client, int from, int to)
    {
        var response = await client.PostAsJsonAsync("/api/OkrObjective/carry-over", new
        {
            fromPeriodId = from,
            toPeriodId = to
        });
        response.EnsureSuccessStatusCode();

        return (await ReadAsync<JsonElement>(response)).GetProperty("data");
    }

    private async Task<List<JsonElement>> CompanyObjectivesAsync(HttpClient client, int periodId)
    {
        var objectives = await ReadAsync<List<JsonElement>>(
            await client.GetAsync($"/api/CompanyObjective?periodId={periodId}"));

        Assert.NotNull(objectives);
        return objectives;
    }

    private async Task<int> CreateCompanyObjectiveAsync(HttpClient admin, string title, int periodId)
    {
        (await admin.PostAsJsonAsync("/api/CompanyObjective/add", new
        {
            title,
            weight = 20,
            periodId
        })).EnsureSuccessStatusCode();

        return (await CompanyObjectivesAsync(admin, periodId))
            .Last(o => o.GetProperty("title").GetString() == title)
            .GetProperty("id").GetInt32();
    }

    private async Task<(int From, int To)> TwoPeriodsAsync(HttpClient admin, string label)
    {
        foreach (var (name, year) in new[] { ($"{label}-from", 2070), ($"{label}-to", 2071) })
        {
            (await admin.PostAsJsonAsync("/api/Period", new
            {
                name,
                startDate = new DateTime(year, 1, 1),
                endDate = new DateTime(year, 3, 31),
                isCurrent = false
            })).EnsureSuccessStatusCode();
        }

        var periods = await ReadAsync<List<JsonElement>>(await admin.GetAsync("/api/Period"));
        Assert.NotNull(periods);

        return (
            periods.First(p => p.GetProperty("name").GetString() == $"{label}-from").GetProperty("id").GetInt32(),
            periods.First(p => p.GetProperty("name").GetString() == $"{label}-to").GetProperty("id").GetInt32());
    }
}
