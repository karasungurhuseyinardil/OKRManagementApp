using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using OkrManagement.Business.Concrete;
using OkrManagement.Business.Options;
using OkrManagement.Common.Enum;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.ViewModel.Dashboard;

namespace OkrManagement.Tests;

/// <summary>
/// The dashboards web and mobile both draw. Who may read which scope follows the
/// reporting line and the Reports permission; the figures follow the same rules
/// as the period report.
/// </summary>
/// <remarks>
/// Seeded line: admin (1) manages manager (2), who manages user (3) and test (4).
/// </remarks>
public class DashboardTests : ApiTestBase
{
    public DashboardTests(OkrApiFactory factory) : base(factory)
    {
    }

    // ---- Who may read what ------------------------------------------------

    [Fact]
    public async Task Anyone_can_read_their_own_dashboard()
    {
        using var user = await CreateUserClientAsync();

        var response = await user.GetAsync("/api/Dashboard/summary?scope=me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/Dashboard/summary?scope=company")]
    [InlineData("/api/Dashboard/summary?scope=me&userId=4")]
    [InlineData("/api/Dashboard/summary?scope=team&userId=2")]
    [InlineData("/api/Dashboard/trend?scope=company")]
    [InlineData("/api/Dashboard/breakdown?scope=company&by=department")]
    public async Task A_regular_user_cannot_read_beyond_themselves(string url)
    {
        using var user = await CreateUserClientAsync();

        var response = await user.GetAsync(url);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task A_manager_can_read_someone_below_them()
    {
        using var manager = await CreateManagerClientAsync();

        var response = await manager.GetAsync($"/api/Dashboard/summary?scope=me&userId={RegularUserId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task A_manager_cannot_read_someone_above_them()
    {
        using var manager = await CreateOtherUserClientAsync();

        var response = await manager.GetAsync($"/api/Dashboard/summary?scope=me&userId={ManagerUserId}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task A_team_covers_everyone_below_its_lead()
    {
        using var admin = await CreateAdminClientAsync();
        await CreateKeyResultAsync(admin, AdminUserId, "Dashboard team probe");

        using var user = await CreateUserClientAsync();
        await CreateKeyResultAsync(user, RegularUserId, "Dashboard team member");

        using var manager = await CreateManagerClientAsync();

        var own = await ReadAsync<JsonElement>(
            await user.GetAsync("/api/Dashboard/summary?scope=me"));
        var team = await ReadAsync<JsonElement>(
            await manager.GetAsync("/api/Dashboard/summary?scope=team"));

        Assert.True(team.GetProperty("objectiveCount").GetInt32() >= own.GetProperty("objectiveCount").GetInt32());

        // The person rows of a team are its members, the lead included, and
        // nobody above the lead.
        var rows = (await ReadAsync<JsonElement>(
                await manager.GetAsync("/api/Dashboard/breakdown?scope=team&by=user")))
            .GetProperty("rows").EnumerateArray()
            .Select(r => r.GetProperty("id").GetInt32())
            .ToList();

        Assert.Contains(ManagerUserId, rows);
        Assert.Contains(RegularUserId, rows);
        Assert.DoesNotContain(AdminUserId, rows);
    }

    [Theory]
    [InlineData("/api/Dashboard/summary?scope=everyone", HttpStatusCode.BadRequest)]
    [InlineData("/api/Dashboard/breakdown?scope=me&by=planet", HttpStatusCode.BadRequest)]
    [InlineData("/api/Dashboard/summary?scope=me&periodId=999999", HttpStatusCode.NotFound)]
    [InlineData("/api/Dashboard/summary?scope=department&departmentId=999999", HttpStatusCode.NotFound)]
    public async Task A_request_that_makes_no_sense_says_why(string url, HttpStatusCode expected)
    {
        using var admin = await CreateAdminClientAsync();

        var response = await admin.GetAsync(url);

        Assert.Equal(expected, response.StatusCode);
    }

    // ---- The figures --------------------------------------------------------

    [Fact]
    public async Task The_company_summary_agrees_with_the_period_report()
    {
        using var admin = await CreateAdminClientAsync();
        var periodId = await CurrentPeriodIdAsync(admin);

        var summary = await ReadAsync<JsonElement>(
            await admin.GetAsync($"/api/Dashboard/summary?scope=company&periodId={periodId}"));
        var report = await ReadAsync<JsonElement>(
            await admin.GetAsync($"/api/Report/period/{periodId}"));

        Assert.Equal(report.GetProperty("objectiveCount").GetInt32(), summary.GetProperty("objectiveCount").GetInt32());
        Assert.Equal(report.GetProperty("averageProgress").GetInt32(), summary.GetProperty("averageProgress").GetInt32());
        Assert.Equal(report.GetProperty("keyResultCount").GetInt32(), summary.GetProperty("keyResultCount").GetInt32());

        // Every objective lands in exactly one health bucket.
        var health = summary.GetProperty("health");
        var bucketed = new[] { "onTrack", "atRisk", "offTrack", "completed", "cancelled" }
            .Sum(name => health.GetProperty(name).GetInt32());
        Assert.Equal(summary.GetProperty("objectiveCount").GetInt32(), bucketed);
    }

    [Fact]
    public async Task The_department_breakdown_accounts_for_every_objective_once()
    {
        using var admin = await CreateAdminClientAsync();

        var summary = await ReadAsync<JsonElement>(await admin.GetAsync("/api/Dashboard/summary?scope=company"));
        var breakdown = await ReadAsync<JsonElement>(await admin.GetAsync("/api/Dashboard/breakdown?scope=company&by=department"));

        Assert.Equal(
            summary.GetProperty("objectiveCount").GetInt32(),
            breakdown.GetProperty("rows").EnumerateArray().Sum(r => r.GetProperty("objectiveCount").GetInt32()));
    }

    [Fact]
    public async Task The_trend_runs_the_whole_period_and_ends_today_at_the_summary_figure()
    {
        using var admin = await CreateAdminClientAsync();

        var summary = await ReadAsync<JsonElement>(await admin.GetAsync("/api/Dashboard/summary?scope=company"));
        var trend = await ReadAsync<JsonElement>(await admin.GetAsync("/api/Dashboard/trend?scope=company"));

        var points = trend.GetProperty("points").EnumerateArray().ToList();
        Assert.True(points.Count >= 2);

        var dates = points.Select(p => p.GetProperty("date").GetDateTime()).ToList();
        Assert.Equal(dates.Order(), dates);

        // Expected reaches 100 at the end of the period.
        Assert.Equal(100, points[^1].GetProperty("expected").GetInt32());

        // The last point with an actual figure is today, which is what the summary reports.
        var lastActual = points.Last(p => p.GetProperty("actual").ValueKind == JsonValueKind.Number);
        Assert.Equal(summary.GetProperty("averageProgress").GetInt32(), lastActual.GetProperty("actual").GetInt32());
    }

    [Fact]
    public async Task A_key_result_due_in_two_days_is_listed_as_due()
    {
        using var user = await CreateUserClientAsync();

        var objectiveResponse = await user.PostAsJsonAsync("/api/OkrObjective/create", new
        {
            title = "Dashboard due objective",
            weight = 10,
            createdByUserId = RegularUserId
        });
        objectiveResponse.EnsureSuccessStatusCode();

        var objectives = await ReadAsync<List<JsonElement>>(await user.GetAsync($"/api/OkrObjective/{RegularUserId}")) ?? [];
        var objectiveId = objectives
            .Last(o => o.GetProperty("title").GetString() == "Dashboard due objective")
            .GetProperty("id").GetInt32();

        var keyResultResponse = await user.PostAsJsonAsync("/api/KeyResult/create", new
        {
            title = "Dashboard due key result",
            targetDate = DateTime.UtcNow.AddDays(2),
            createdByUserId = RegularUserId,
            okrObjectiveId = objectiveId
        });
        keyResultResponse.EnsureSuccessStatusCode();

        var attention = await ReadAsync<JsonElement>(await user.GetAsync("/api/Dashboard/attention?scope=me"));

        var due = attention.GetProperty("dueSoon").EnumerateArray()
            .Single(item => item.GetProperty("title").GetString() == "Dashboard due key result");
        Assert.InRange(due.GetProperty("daysLeft").GetInt32(), 1, 2);
        Assert.Equal(objectiveId, due.GetProperty("objectiveId").GetInt32());
    }

    [Fact]
    public async Task The_alignment_tree_hides_what_the_caller_may_not_open_but_still_counts_it()
    {
        using var admin = await CreateAdminClientAsync();
        using var user = await CreateUserClientAsync();

        var full = await ReadAsync<JsonElement>(await admin.GetAsync("/api/Dashboard/alignment"));
        var limited = await ReadAsync<JsonElement>(await user.GetAsync("/api/Dashboard/alignment"));

        var fullNodes = full.GetProperty("companyObjectives").EnumerateArray().ToList();
        var limitedNodes = limited.GetProperty("companyObjectives").EnumerateArray().ToList();

        Assert.Equal(fullNodes.Count, limitedNodes.Count);
        Assert.All(fullNodes, node => Assert.Equal(0, node.GetProperty("hiddenChildCount").GetInt32()));

        for (var i = 0; i < fullNodes.Count; i++)
        {
            Assert.Equal(
                fullNodes[i].GetProperty("children").GetArrayLength(),
                limitedNodes[i].GetProperty("children").GetArrayLength() +
                limitedNodes[i].GetProperty("hiddenChildCount").GetInt32());
        }
    }

    // ---- The arithmetic, on its own -----------------------------------------

    private static readonly DashboardOptions Options = new();

    private static readonly DashboardPeriod Quarter =
        new(1, "Q", new DateTime(2030, 1, 1), new DateTime(2030, 4, 1), IsClosed: false);

    [Theory]
    [InlineData(50, 50, DashboardHealth.OnTrack)]
    [InlineData(40, 50, DashboardHealth.OnTrack)]
    [InlineData(39, 50, DashboardHealth.AtRisk)]
    [InlineData(25, 50, DashboardHealth.AtRisk)]
    [InlineData(24, 50, DashboardHealth.OffTrack)]
    [InlineData(100, 100, DashboardHealth.Completed)]
    public void Health_is_the_gap_to_the_calendar(int progress, int expected, string health)
    {
        Assert.Equal(health, DashboardCalculator.HealthOf(progress, expected, (int)OkrStatus.DevamEdiyor, Options));
    }

    [Fact]
    public void Cancelled_and_completed_are_decided_before_the_gap()
    {
        Assert.Equal(DashboardHealth.Cancelled,
            DashboardCalculator.HealthOf(0, 100, (int)OkrStatus.Vazgecildi, Options));
        Assert.Equal(DashboardHealth.Completed,
            DashboardCalculator.HealthOf(10, 100, (int)OkrStatus.Tamamlandi, Options));
    }

    [Fact]
    public void A_cancelled_objective_is_left_out_of_the_average()
    {
        var objectives = new[]
        {
            Objective(80, (int)OkrStatus.DevamEdiyor),
            Objective(0, (int)OkrStatus.Vazgecildi)
        };

        Assert.Equal(80, DashboardCalculator.AverageOf(objectives, o => o.Progress));
    }

    [Fact]
    public void A_past_figure_is_read_from_the_recorded_updates()
    {
        var now = new DateTime(2030, 3, 1);
        var keyResult = new DashboardKeyResult(
            1, "KR", 1, "Owner", 1, Progress: 70, TargetDate: Quarter.EndDate, UpdatedDate: now,
            Transactions:
            [
                new DashboardTransaction(new DateTime(2030, 1, 10), 0, 20),
                new DashboardTransaction(new DateTime(2030, 2, 10), 20, 50)
            ]);

        Assert.Equal(0, DashboardCalculator.KeyResultProgressAt(keyResult, new DateTime(2030, 1, 5), now));
        Assert.Equal(20, DashboardCalculator.KeyResultProgressAt(keyResult, new DateTime(2030, 1, 20), now));
        Assert.Equal(50, DashboardCalculator.KeyResultProgressAt(keyResult, new DateTime(2030, 2, 20), now));

        // Today is the stored figure, whatever wrote it.
        Assert.Equal(70, DashboardCalculator.KeyResultProgressAt(keyResult, now, now));
    }

    [Fact]
    public void Expected_runs_from_the_period_start_to_the_target_date()
    {
        var keyResult = new DashboardKeyResult(
            1, "KR", 1, "Owner", 1, 0, TargetDate: new DateTime(2030, 1, 11), UpdatedDate: Quarter.StartDate, []);

        Assert.Equal(0, DashboardCalculator.ExpectedFor(keyResult, Quarter, Quarter.StartDate));
        Assert.Equal(50, DashboardCalculator.ExpectedFor(keyResult, Quarter, new DateTime(2030, 1, 6)));
        Assert.Equal(100, DashboardCalculator.ExpectedFor(keyResult, Quarter, new DateTime(2030, 2, 1)));
    }

    [Fact]
    public void The_trend_leaves_the_future_blank()
    {
        var now = new DateTime(2030, 2, 1);
        var points = DashboardCalculator.Trend([Objective(30, (int)OkrStatus.DevamEdiyor)], Quarter, now);

        Assert.Contains(points, p => p.Date == now && p.Actual == 30);
        Assert.All(points.Where(p => p.Date > now), p => Assert.Null(p.Actual));
        Assert.Equal(100, points[^1].Expected);
    }

    private static DashboardObjective Objective(int progress, int statusId) =>
        new(1, "O", 1, progress, statusId, Quarter.StartDate, [1], []);

    private static async Task<int> CurrentPeriodIdAsync(HttpClient client)
    {
        var current = await ReadAsync<JsonElement>(await client.GetAsync("/api/Period/current"));
        return current.GetProperty("id").GetInt32();
    }
}
