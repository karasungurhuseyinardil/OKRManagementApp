using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OkrManagement.Business.Abstract;
using OkrManagement.DataAccess.Concrete.Context;

namespace OkrManagement.Tests;

/// <summary>
/// Progress shown as derived has to be derived. Every write keeps it so; startup
/// settles whatever was typed in before - seed data among it - except in closed
/// periods, which keep the figures they were closed with.
/// </summary>
public class ProgressRecalculationTests : ApiTestBase
{
    public ProgressRecalculationTests(OkrApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task After_startup_every_derived_figure_agrees_with_what_it_is_derived_from()
    {
        using var scope = Factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<OkrManagementContext>();

        // The seeder types 60 here while its two key results, 100 and 50, average 75.
        var seeded = await context.OkrObjectives.AsNoTracking()
            .SingleAsync(o => o.Title == "Takım Performansını İyileştir");
        Assert.Equal(75, seeded.Progress);

        var closedPeriodIds = await context.Periods.AsNoTracking()
            .Where(p => p.IsClosed).Select(p => (int?)p.Id).ToListAsync();

        var objectives = await context.OkrObjectives.AsNoTracking()
            .Where(o => o.IsActive && !closedPeriodIds.Contains(o.PeriodId)).ToListAsync();
        var keyResults = await context.KeyResults.AsNoTracking().Where(kr => kr.IsActive).ToListAsync();

        foreach (var objective in objectives)
        {
            var own = keyResults.Where(kr => kr.OkrObjectiveId == objective.Id).ToList();
            if (own.Count == 0)
            {
                continue;
            }

            var expected = (int)Math.Round(
                own.Sum(kr => (double)(kr.Progress ?? 0) * Math.Max(kr.Weight, 1)) / own.Sum(kr => Math.Max(kr.Weight, 1)));

            Assert.True(expected == objective.Progress,
                $"\"{objective.Title}\" reads {objective.Progress}, its key results say {expected}.");
        }

        var links = await context.CompanyObjectiveOkrObjectives.AsNoTracking().Where(l => l.IsActive).ToListAsync();
        var companyObjectives = await context.CompanyObjectives.AsNoTracking()
            .Where(co => co.IsActive && !closedPeriodIds.Contains(co.PeriodId)).ToListAsync();

        foreach (var companyObjective in companyObjectives)
        {
            var linkedIds = links.Where(l => l.CompanyObjectiveId == companyObjective.Id).Select(l => l.ObjectiveId).ToList();
            // A cancelled objective (3) counts towards nothing above it.
            var linked = objectives.Where(o => linkedIds.Contains(o.Id) && o.StatusId != 3).ToList();
            if (linked.Count == 0)
            {
                continue;
            }

            var totalWeight = linked.Sum(o => o.Weight);
            var expected = totalWeight > 0
                ? (int)Math.Round(linked.Sum(o => (double)(o.Progress ?? 0) * o.Weight) / totalWeight)
                : (int)Math.Round(linked.Average(o => (double)(o.Progress ?? 0)));

            Assert.True(expected == companyObjective.Progress,
                $"\"{companyObjective.Title}\" reads {companyObjective.Progress}, its objectives say {expected}.");
        }
    }

    [Fact]
    public async Task A_figure_typed_over_a_derived_one_is_put_back_once()
    {
        using var manager = await CreateManagerClientAsync();

        var keyResultId = await CreateKeyResultAsync(manager, ManagerUserId, "Put back");
        (await manager.PutAsJsonAsync($"/api/KeyResult/{keyResultId}", new { progress = 40 }))
            .EnsureSuccessStatusCode();

        var objectiveId = await ObjectiveOfKeyResultAsync(keyResultId);
        Assert.Equal(40, await ObjectiveProgressAsync(objectiveId));

        // Written straight to the table, the way seed data and older rows were.
        await SetObjectiveProgressAsync(objectiveId, 90);

        Assert.True(await RecalculateAllAsync() >= 1);
        Assert.Equal(40, await ObjectiveProgressAsync(objectiveId));

        // Nothing left to settle.
        Assert.Equal(0, await RecalculateAllAsync());
    }

    [Fact]
    public async Task A_closed_period_keeps_the_figures_it_was_closed_with()
    {
        using var admin = await CreateAdminClientAsync();
        using var manager = await CreateManagerClientAsync();

        (await admin.PostAsJsonAsync("/api/Period", new
        {
            name = "recalc-closed",
            startDate = new DateTime(2095, 1, 1),
            endDate = new DateTime(2095, 3, 31),
            isCurrent = false
        })).EnsureSuccessStatusCode();

        var periods = await ReadAsync<List<JsonElement>>(await admin.GetAsync("/api/Period"));
        Assert.NotNull(periods);
        var periodId = periods.First(p => p.GetProperty("name").GetString() == "recalc-closed")
            .GetProperty("id").GetInt32();

        (await manager.PostAsJsonAsync("/api/OkrObjective/create", new
        {
            title = "Reviewed and closed",
            weight = 10,
            createdByUserId = ManagerUserId,
            periodId
        })).EnsureSuccessStatusCode();

        var objectives = await ReadAsync<List<JsonElement>>(
            await manager.GetAsync($"/api/OkrObjective/{ManagerUserId}?periodId={periodId}"));
        Assert.NotNull(objectives);
        var objectiveId = objectives.Single(o => o.GetProperty("title").GetString() == "Reviewed and closed")
            .GetProperty("id").GetInt32();

        (await manager.PostAsJsonAsync("/api/KeyResult/create", new
        {
            title = "Counted at review",
            targetDate = new DateTime(2095, 3, 1),
            createdByUserId = ManagerUserId,
            okrObjectiveId = objectiveId
        })).EnsureSuccessStatusCode();

        (await admin.PostAsync($"/api/Period/{periodId}/close", null)).EnsureSuccessStatusCode();

        // Disagrees with its key result, and stays that way: the review read it.
        await SetObjectiveProgressAsync(objectiveId, 90);
        await RecalculateAllAsync();

        Assert.Equal(90, await ObjectiveProgressAsync(objectiveId));
    }

    private async Task<int> RecalculateAllAsync()
    {
        using var scope = Factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IProgressRollupService>().RecalculateAllAsync();
    }

    private async Task SetObjectiveProgressAsync(int objectiveId, int progress)
    {
        using var scope = Factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<OkrManagementContext>();

        var objective = await context.OkrObjectives.SingleAsync(o => o.Id == objectiveId);
        objective.Progress = progress;
        await context.SaveChangesAsync();
    }

    private async Task<int?> ObjectiveProgressAsync(int objectiveId)
    {
        using var scope = Factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<OkrManagementContext>();

        return await context.OkrObjectives.AsNoTracking()
            .Where(o => o.Id == objectiveId).Select(o => o.Progress).SingleAsync();
    }

    private async Task<int> ObjectiveOfKeyResultAsync(int keyResultId)
    {
        using var scope = Factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<OkrManagementContext>();

        return await context.KeyResults.AsNoTracking()
            .Where(kr => kr.Id == keyResultId).Select(kr => kr.OkrObjectiveId).SingleAsync();
    }
}
