using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OkrManagement.Business.Utilities;
using OkrManagement.Common.Security;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.DataAccess.Concrete.Context;
using OkrManagement.Entity.Concrete;

namespace OkrManagement.Tests;

/// <summary>
/// A TeamOKRs permission reaches the holder's own team and no further: the
/// people below them, and the members of a department they manage. The seeded
/// manager has it; the people here are placed inside and outside their team.
/// </summary>
public class TeamAccessTests : ApiTestBase
{
    private const int EngineeringId = 2;
    private const int OtherDepartmentId = 1;

    public TeamAccessTests(OkrApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task A_manager_has_no_reach_outside_their_team()
    {
        // Reports to the administrator, in a department someone else runs.
        var (userId, outsider) = await AddPersonAsync(AdminUserId, OtherDepartmentId);
        using var _ = outsider;
        using var manager = await CreateManagerClientAsync();

        var objectiveId = await CreateObjectiveAsync(outsider, userId);
        var keyResultId = await AddKeyResultAsync(outsider, userId, objectiveId);

        var responses = new Dictionary<string, HttpResponseMessage>
        {
            ["list"] = await manager.GetAsync($"/api/OkrObjective/{userId}"),
            ["objective history"] = await manager.GetAsync($"/api/OkrObjectiveTransaction/{objectiveId}"),
            ["key result history"] = await manager.GetAsync($"/api/KeyResultTransaction/{keyResultId}"),
            ["inbox"] = await manager.GetAsync($"/api/Suggestion/{userId}"),
            ["update"] = await manager.PutAsJsonAsync($"/api/OkrObjective/{objectiveId}", new { title = "Taken over" }),
            ["department update"] = await manager.PutAsJsonAsync($"/api/OkrObjective/departmentObjectivePut/{objectiveId}",
                new { title = "Taken over", weight = 5, statusId = 1, companyObjectiveId = 1 }),
            ["status"] = await manager.PostAsJsonAsync("/api/OkrObjectiveTransaction",
                new { okrObjectiveId = objectiveId, content = "Cancelled", statusId = 3 }),
            ["check-in"] = await manager.PostAsJsonAsync($"/api/KeyResult/{keyResultId}/check-in", new { progress = 90 }),
            ["new key result"] = await manager.PostAsJsonAsync("/api/KeyResult/create", new
            {
                title = "Added from outside",
                okrObjectiveId = objectiveId,
                targetDate = DateTime.UtcNow.AddDays(20),
                createdByUserId = ManagerUserId
            })
        };

        Assert.All(responses, r => Assert.True(r.Value.StatusCode == HttpStatusCode.Forbidden, $"{r.Key}: {r.Value.StatusCode}"));

        var mine = Assert.Single(await ObjectivesAsync(outsider, userId));
        Assert.NotEqual("Taken over", mine.GetProperty("title").GetString());
        Assert.Equal(0, mine.GetProperty("progress").GetInt32());
    }

    [Fact]
    public async Task A_manager_reaches_the_people_below_the_people_below_them()
    {
        var (userId, person) = await AddPersonAsync(RegularUserId, OtherDepartmentId);
        using var _ = person;

        await AssertManagerReachesAsync(userId, person);
    }

    [Fact]
    public async Task A_department_manager_reaches_its_members_whoever_they_report_to()
    {
        var (userId, person) = await AddPersonAsync(AdminUserId, EngineeringId);
        using var _ = person;

        await AssertManagerReachesAsync(userId, person);
    }

    [Fact]
    public async Task A_manager_cannot_read_the_okrs_of_the_person_above_them()
    {
        using var manager = await CreateManagerClientAsync();

        var response = await manager.GetAsync($"/api/OkrObjective/{AdminUserId}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Leading_someone_is_not_enough_without_the_permission()
    {
        var (userId, person) = await AddPersonAsync(RegularUserId, OtherDepartmentId);
        using var _ = person;
        using var lead = await CreateUserClientAsync();

        var response = await lead.GetAsync($"/api/OkrObjective/{userId}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task An_admin_reaches_everyone()
    {
        var (userId, person) = await AddPersonAsync(null, null);
        using var _ = person;
        using var admin = await CreateAdminClientAsync();

        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"/api/OkrObjective/{userId}")).StatusCode);
    }

    [Fact]
    public void A_loop_in_the_reporting_line_ends_the_walk()
    {
        var people = new[]
        {
            new DashboardPerson(1, "One", 2, null, null),
            new DashboardPerson(2, "Two", 3, null, null),
            new DashboardPerson(3, "Three", 1, null, null)
        }.ToDictionary(p => p.Id);

        Assert.True(ReportingLine.IsBelow(1, 3, people));
        Assert.False(ReportingLine.IsBelow(1, 99, people));
    }

    private async Task AssertManagerReachesAsync(int userId, HttpClient person)
    {
        using var manager = await CreateManagerClientAsync();

        var objectiveId = await CreateObjectiveAsync(person, userId);
        var keyResultId = await AddKeyResultAsync(person, userId, objectiveId);

        (await manager.PostAsJsonAsync($"/api/KeyResult/{keyResultId}/check-in", new { progress = 40 }))
            .EnsureSuccessStatusCode();
        (await manager.PutAsJsonAsync($"/api/OkrObjective/{objectiveId}", new { title = "Reworded together" }))
            .EnsureSuccessStatusCode();

        var seen = Assert.Single(await ObjectivesAsync(manager, userId));
        Assert.Equal("Reworded together", seen.GetProperty("title").GetString());
        Assert.Equal(40, seen.GetProperty("progress").GetInt32());

        // The seeded Manager role edits but does not delete.
        Assert.Equal(HttpStatusCode.Forbidden,
            (await manager.DeleteAsync($"/api/OkrObjective/{objectiveId}")).StatusCode);
    }

    private async Task<(int Id, HttpClient Client)> AddPersonAsync(int? managerId, int? departmentId)
    {
        const string password = "a-long-test-password";
        var email = $"team-{Guid.NewGuid():N}@example.test";
        int id;

        using (var scope = Factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<OkrManagementContext>();
            var template = await context.Users.IgnoreQueryFilters().AsNoTracking().FirstAsync(u => u.Id == RegularUserId);
            var role = await context.UserRoles.IgnoreQueryFilters().AsNoTracking()
                .FirstAsync(r => r.UserId == RegularUserId && r.IsActive);

            var user = new User
            {
                CompanyId = template.CompanyId,
                FirstName = "Team",
                LastName = "Member",
                EmailAddress = email,
                NormalizedSearch = email,
                PasswordHash = PasswordHasher.Hash(password),
                ManagerID = managerId,
                DepartmentID = departmentId,
                IsActive = true
            };
            context.Users.Add(user);
            await context.SaveChangesAsync();

            context.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = role.RoleId, IsActive = true });
            await context.SaveChangesAsync();
            id = user.Id;
        }

        return (id, await CreateClientAsAsync(email, password));
    }

    private static async Task<int> CreateObjectiveAsync(HttpClient client, int userId)
    {
        (await client.PostAsJsonAsync("/api/OkrObjective/create", new
        {
            title = "Theirs alone",
            weight = 10,
            createdByUserId = userId
        })).EnsureSuccessStatusCode();

        return Assert.Single(await ObjectivesAsync(client, userId)).GetProperty("id").GetInt32();
    }

    private static async Task<int> AddKeyResultAsync(HttpClient client, int userId, int objectiveId)
    {
        (await client.PostAsJsonAsync("/api/KeyResult/create", new
        {
            title = "A step",
            okrObjectiveId = objectiveId,
            targetDate = DateTime.UtcNow.AddDays(20),
            createdByUserId = userId
        })).EnsureSuccessStatusCode();

        return Assert.Single(Assert.Single(await ObjectivesAsync(client, userId))
            .GetProperty("keyResults").EnumerateArray().ToList()).GetProperty("id").GetInt32();
    }

    private static async Task<List<JsonElement>> ObjectivesAsync(HttpClient client, int userId) =>
        await ReadAsync<List<JsonElement>>(await client.GetAsync($"/api/OkrObjective/{userId}")) ?? [];
}
