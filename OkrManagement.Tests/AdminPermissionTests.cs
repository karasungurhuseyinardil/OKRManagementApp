using System.Net;
using System.Net.Http.Json;

namespace OkrManagement.Tests;

/// <summary>
/// A permission names a module and an action. Holding one action must not grant
/// the others: the seeded manager has Users.View and Departments.View, and
/// nothing more on those modules.
/// </summary>
public class AdminPermissionTests : ApiTestBase
{
    public AdminPermissionTests(OkrApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task A_manager_with_only_view_cannot_create_a_user()
    {
        using var manager = await CreateManagerClientAsync();

        var response = await manager.PostAsJsonAsync("/api/User/create", new
        {
            firstName = "Should",
            lastName = "NotExist",
            emailAddress = "should.not.exist@example.com",
            password = "shouldnot123",
            roleId = 3,
            departmentID = 1
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task A_manager_with_only_view_cannot_delete_a_user()
    {
        using var manager = await CreateManagerClientAsync();

        var response = await manager.DeleteAsync($"/api/User/{OtherRegularUserId}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task A_manager_with_only_view_cannot_assign_roles()
    {
        using var manager = await CreateManagerClientAsync();

        var response = await manager.PostAsync($"/api/User/{RegularUserId}/roles/1", null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task A_manager_with_only_view_cannot_create_a_department()
    {
        using var manager = await CreateManagerClientAsync();

        var response = await manager.PostAsJsonAsync("/api/Department", new { name = "Shadow Department" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task An_admin_can_still_do_all_of_it()
    {
        using var admin = await CreateAdminClientAsync();

        var create = await admin.PostAsJsonAsync("/api/User/create", new
        {
            firstName = "Properly",
            lastName = "Created",
            emailAddress = "properly.created@example.com",
            password = "properly123",
            roleId = 3,
            departmentID = 1
        });

        Assert.Equal(HttpStatusCode.OK, create.StatusCode);

        var department = await admin.PostAsJsonAsync("/api/Department", new { name = "Proper Department" });
        Assert.Equal(HttpStatusCode.OK, department.StatusCode);
    }
}
