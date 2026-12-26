using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace OkrManagement.Tests;

/// <summary>
/// The end-of-period report is organization-wide, so it follows the Reports
/// permission, and its numbers are scoped to one period.
/// </summary>
public class ReportTests : ApiTestBase
{
    public ReportTests(OkrApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task A_regular_user_cannot_read_a_report()
    {
        using var client = await CreateUserClientAsync();

        var response = await client.GetAsync($"/api/Report/period/{await CurrentPeriodIdAsync(client)}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task A_manager_can_read_a_report()
    {
        using var manager = await CreateManagerClientAsync();

        var response = await manager.GetAsync($"/api/Report/period/{await CurrentPeriodIdAsync(manager)}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task A_report_for_a_period_that_does_not_exist_is_a_404()
    {
        using var admin = await CreateAdminClientAsync();

        var response = await admin.GetAsync("/api/Report/period/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task The_report_totals_the_period_and_breaks_it_down_by_department()
    {
        using var admin = await CreateAdminClientAsync();

        var report = await ReadAsync<JsonElement>(
            await admin.GetAsync($"/api/Report/period/{await CurrentPeriodIdAsync(admin)}"));

        // The seeded quarter has objectives across the seeded departments.
        Assert.True(report.GetProperty("objectiveCount").GetInt32() > 0);
        Assert.True(report.GetProperty("companyObjectiveCount").GetInt32() > 0);
        Assert.True(report.GetProperty("keyResultCount").GetInt32() > 0);

        var departments = report.GetProperty("departments").EnumerateArray().ToList();
        Assert.NotEmpty(departments);

        // The rows have to account for every objective in the period.
        Assert.Equal(
            report.GetProperty("objectiveCount").GetInt32(),
            departments.Sum(d => d.GetProperty("objectiveCount").GetInt32()));
    }

    [Fact]
    public async Task An_empty_period_reports_zeroes_rather_than_failing()
    {
        using var admin = await CreateAdminClientAsync();

        var create = await admin.PostAsJsonAsync("/api/Period", new
        {
            name = "2097-Q1",
            startDate = new DateTime(2097, 1, 1),
            endDate = new DateTime(2097, 3, 31),
            isCurrent = false
        });
        create.EnsureSuccessStatusCode();

        var periods = await ReadAsync<List<JsonElement>>(await admin.GetAsync("/api/Period"));
        Assert.NotNull(periods);

        var emptyPeriodId = periods
            .First(p => p.GetProperty("name").GetString() == "2097-Q1")
            .GetProperty("id").GetInt32();

        var report = await ReadAsync<JsonElement>(await admin.GetAsync($"/api/Report/period/{emptyPeriodId}"));

        Assert.Equal(0, report.GetProperty("objectiveCount").GetInt32());
        Assert.Equal(0, report.GetProperty("averageProgress").GetInt32());
        Assert.Empty(report.GetProperty("departments").EnumerateArray());
    }

    [Fact]
    public async Task The_export_is_a_csv_file_with_a_header_and_a_total_row()
    {
        using var admin = await CreateAdminClientAsync();

        var response = await admin.GetAsync($"/api/Report/period/{await CurrentPeriodIdAsync(admin)}/export");
        response.EnsureSuccessStatusCode();

        Assert.Equal("text/csv", response.Content.Headers.ContentType?.MediaType);

        var bytes = await response.Content.ReadAsByteArrayAsync();

        // The BOM is what makes Excel read it as UTF-8.
        Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, bytes.Take(3).ToArray());

        var csv = Encoding.UTF8.GetString(bytes);
        var lines = csv.Split('\n', StringSplitOptions.RemoveEmptyEntries);

        Assert.Contains("Departman", lines[0]);
        Assert.Contains("Ortalama", lines[0]);
        Assert.Contains(lines, line => line.Contains("TOPLAM"));

        // Semicolons, so Excel in a Turkish locale splits the columns - ten of
        // them, cancelled objectives included.
        Assert.Equal(9, lines[0].Count(c => c == ';'));
        Assert.Contains("Vazgeçilen", lines[0]);
    }

    [Fact]
    public async Task A_name_that_looks_like_a_formula_is_exported_as_text()
    {
        using var admin = await CreateAdminClientAsync();
        (await admin.PostAsJsonAsync("/api/Period", new
        {
            name = "=1+1",
            startDate = new DateTime(2097, 1, 1),
            endDate = new DateTime(2097, 3, 31),
            isCurrent = false
        })).EnsureSuccessStatusCode();

        var periods = await ReadAsync<List<JsonElement>>(await admin.GetAsync("/api/Period")) ?? [];
        var id = periods.Single(p => p.GetProperty("name").GetString() == "=1+1").GetProperty("id").GetInt32();

        var csv = await admin.GetStringAsync($"/api/Report/period/{id}/export");

        Assert.Contains("\n'=1+1;", csv);
        Assert.DoesNotContain("\n=1+1;", csv);
    }

    [Fact]
    public async Task Cancelled_objectives_are_counted_apart_and_completed_ones_count_as_done()
    {
        using var admin = await CreateAdminClientAsync();
        using var user = await CreateUserClientAsync();

        (await admin.PostAsJsonAsync("/api/Period", new
        {
            name = "2098-Q1",
            startDate = new DateTime(2098, 1, 1),
            endDate = new DateTime(2098, 3, 31),
            isCurrent = false
        })).EnsureSuccessStatusCode();

        var periods = await ReadAsync<List<JsonElement>>(await admin.GetAsync("/api/Period"));
        Assert.NotNull(periods);
        var periodId = periods.First(p => p.GetProperty("name").GetString() == "2098-Q1").GetProperty("id").GetInt32();

        var going = await CreateObjectiveAsync(user, "Going well", periodId);
        var calledDone = await CreateObjectiveAsync(user, "Called done at thirty", periodId);
        var givenUp = await CreateObjectiveAsync(user, "Given up at ten", periodId);

        (await user.PutAsJsonAsync($"/api/OkrObjective/{going}", new { progress = 80 })).EnsureSuccessStatusCode();
        (await user.PutAsJsonAsync($"/api/OkrObjective/{calledDone}", new { progress = 30 })).EnsureSuccessStatusCode();
        (await user.PutAsJsonAsync($"/api/OkrObjective/{givenUp}", new { progress = 10 })).EnsureSuccessStatusCode();

        await SetStatusAsync(user, calledDone, 2);
        await SetStatusAsync(user, givenUp, 3);

        var report = await ReadAsync<JsonElement>(await admin.GetAsync($"/api/Report/period/{periodId}"));

        // Every objective is still counted, so the rows add up.
        Assert.Equal(3, report.GetProperty("objectiveCount").GetInt32());
        Assert.Equal(1, report.GetProperty("cancelledObjectiveCount").GetInt32());

        // Marked done short of 100 is done, not at risk; given up is neither.
        Assert.Equal(1, report.GetProperty("completedObjectiveCount").GetInt32());
        Assert.Equal(0, report.GetProperty("atRiskObjectiveCount").GetInt32());

        // (80 + 30) / 2 - the cancelled ten stays out of it.
        Assert.Equal(55, report.GetProperty("averageProgress").GetInt32());

        var row = Assert.Single(report.GetProperty("departments").EnumerateArray());
        Assert.Equal(1, row.GetProperty("cancelledObjectiveCount").GetInt32());
        Assert.Equal(55, row.GetProperty("averageProgress").GetInt32());
    }

    private static async Task<int> CreateObjectiveAsync(HttpClient user, string title, int periodId)
    {
        (await user.PostAsJsonAsync("/api/OkrObjective/create", new
        {
            title,
            weight = 10,
            createdByUserId = RegularUserId,
            periodId
        })).EnsureSuccessStatusCode();

        var objectives = await ReadAsync<List<JsonElement>>(
            await user.GetAsync($"/api/OkrObjective/{RegularUserId}?periodId={periodId}"));
        Assert.NotNull(objectives);
        return objectives.Single(o => o.GetProperty("title").GetString() == title).GetProperty("id").GetInt32();
    }

    private static async Task SetStatusAsync(HttpClient client, int objectiveId, int statusId)
    {
        (await client.PostAsJsonAsync("/api/OkrObjectiveTransaction", new
        {
            okrObjectiveId = objectiveId,
            content = $"Status {statusId}",
            statusId
        })).EnsureSuccessStatusCode();
    }

    private async Task<int> CurrentPeriodIdAsync(HttpClient client)
    {
        var period = await ReadAsync<JsonElement>(await client.GetAsync("/api/Period/current"));

        return period.GetProperty("id").GetInt32();
    }
}
