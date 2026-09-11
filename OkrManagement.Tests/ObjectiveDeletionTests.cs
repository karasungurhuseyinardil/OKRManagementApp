using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OkrManagement.Business.Abstract;
using OkrManagement.DataAccess.Concrete.Context;

namespace OkrManagement.Tests;

/// <summary>
/// Deleting either end of a department-to-company link closes the link. A
/// company objective stops counting what was deleted, and one left with nothing
/// under it goes back to being tracked by hand.
/// </summary>
public class ObjectiveDeletionTests : ApiTestBase
{
    public ObjectiveDeletionTests(OkrApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Deleting_a_department_objective_takes_it_out_of_the_company_figure()
    {
        using var admin = await CreateAdminClientAsync();
        using var manager = await CreateManagerClientAsync();

        var period = await PeriodAsync(admin, "delete-rollup", 2100);
        var company = await CreateCompanyObjectiveAsync(admin, "Shared by two", period);

        var done = await FileDepartmentObjectiveAsync(manager, "Finished half", company, period);
        var dropped = await FileDepartmentObjectiveAsync(manager, "Dropped half", company, period);

        (await manager.PutAsJsonAsync($"/api/OkrObjective/{done}", new { progress = 100 })).EnsureSuccessStatusCode();
        Assert.Equal(50, (await CompanyObjectiveAsync(admin, company, period)).GetProperty("progress").GetDecimal());

        (await manager.DeleteAsync($"/api/OkrObjective/{dropped}")).EnsureSuccessStatusCode();

        Assert.Equal(100, (await CompanyObjectiveAsync(admin, company, period)).GetProperty("progress").GetDecimal());
    }

    [Fact]
    public async Task A_company_objective_that_loses_its_last_department_objective_is_tracked_by_hand_again()
    {
        using var admin = await CreateAdminClientAsync();
        using var manager = await CreateManagerClientAsync();

        var period = await PeriodAsync(admin, "delete-last", 2101);
        var company = await CreateCompanyObjectiveAsync(admin, "Left on its own", period);
        var only = await FileDepartmentObjectiveAsync(manager, "The only one", company, period);

        (await manager.DeleteAsync($"/api/OkrObjective/{only}")).EnsureSuccessStatusCode();

        Assert.False((await CompanyObjectiveAsync(admin, company, period)).GetProperty("isProgressDerived").GetBoolean());

        // Before, a value sent here was ignored as derived - from nothing.
        (await admin.PutAsJsonAsync($"/api/CompanyObjective/{company}", new { progress = 30 })).EnsureSuccessStatusCode();
        Assert.Equal(30, (await CompanyObjectiveAsync(admin, company, period)).GetProperty("progress").GetDecimal());
    }

    [Fact]
    public async Task Deleting_a_company_objective_unlinks_its_department_objectives()
    {
        using var admin = await CreateAdminClientAsync();
        using var manager = await CreateManagerClientAsync();

        var period = await PeriodAsync(admin, "delete-company", 2102);
        var company = await CreateCompanyObjectiveAsync(admin, "Cancelled this quarter", period);
        var objective = await FileDepartmentObjectiveAsync(manager, "Needs a new home", company, period);

        (await admin.DeleteAsync($"/api/CompanyObjective/{company}")).EnsureSuccessStatusCode();

        var listed = await ManagerObjectiveAsync(manager, objective, period);
        Assert.Equal(JsonValueKind.Null, listed.GetProperty("companyObjectiveId").ValueKind);
        Assert.Equal(JsonValueKind.Null, listed.GetProperty("companyObjectiveTitle").ValueKind);
    }

    [Fact]
    public async Task Startup_closes_links_left_behind_by_older_deletes()
    {
        using var admin = await CreateAdminClientAsync();
        using var manager = await CreateManagerClientAsync();

        var period = await PeriodAsync(admin, "delete-dangling", 2103);
        var company = await CreateCompanyObjectiveAsync(admin, "Stuck as derived", period);
        var objective = await FileDepartmentObjectiveAsync(manager, "Deleted the old way", company, period);

        // What a delete used to do: the objective goes, its link stays.
        using (var scope = Factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<OkrManagementContext>();
            var row = await context.OkrObjectives.SingleAsync(o => o.Id == objective);
            row.IsActive = false;
            await context.SaveChangesAsync();
        }

        // The listing already reads it right - a link to a deleted objective
        // counts for nothing - but the row itself is still open.
        Assert.False((await CompanyObjectiveAsync(admin, company, period)).GetProperty("isProgressDerived").GetBoolean());
        Assert.True(await LinkIsOpenAsync(objective));

        using (var scope = Factory.Services.CreateScope())
        {
            Assert.True(await scope.ServiceProvider.GetRequiredService<IProgressRollupService>().RecalculateAllAsync() >= 1);
        }

        Assert.False(await LinkIsOpenAsync(objective));
    }

    private async Task<bool> LinkIsOpenAsync(int objectiveId)
    {
        using var scope = Factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<OkrManagementContext>();

        return await context.CompanyObjectiveOkrObjectives.AnyAsync(l => l.ObjectiveId == objectiveId && l.IsActive);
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

    private static async Task<JsonElement> ManagerObjectiveAsync(HttpClient manager, int objectiveId, int periodId)
    {
        var objectives = await ReadAsync<List<JsonElement>>(
            await manager.GetAsync($"/api/OkrObjective/{ManagerUserId}?periodId={periodId}"));

        Assert.NotNull(objectives);
        return objectives.Single(o => o.GetProperty("id").GetInt32() == objectiveId);
    }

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
