using System.Net;
using System.Net.Http.Json;

namespace OkrManagement.Tests;

/// <summary>
/// A user's record - e-mail, roles, manager, colleagues - is read by that user,
/// by anyone above them in the reporting line (what the organisation tree
/// walks), and by anyone holding Users.View. Nobody else, whether or not the id
/// exists.
/// </summary>
public class UserDetailAuthorizationTests : ApiTestBase
{
    public UserDetailAuthorizationTests(OkrApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task A_user_reads_their_own_record()
    {
        using var user = await CreateUserClientAsync();

        Assert.Equal(HttpStatusCode.OK, (await user.GetAsync($"/api/User/{RegularUserId}")).StatusCode);
    }

    [Fact]
    public async Task A_user_cannot_read_someone_outside_their_reporting_line()
    {
        using var user = await CreateOtherUserClientAsync();

        Assert.Equal(HttpStatusCode.Forbidden, (await user.GetAsync($"/api/User/{AdminUserId}")).StatusCode);
    }

    [Fact]
    public async Task Users_View_reads_anyone()
    {
        using var manager = await CreateManagerClientAsync();

        Assert.Equal(HttpStatusCode.OK, (await manager.GetAsync($"/api/User/{OtherRegularUserId}")).StatusCode);
    }

    [Fact]
    public async Task A_user_reads_the_people_who_report_to_them()
    {
        using var admin = await CreateAdminClientAsync();
        using var lead = await CreateUserClientAsync();

        // The lead holds OrganizationTree.View only; the tree reads each report.
        (await admin.PutAsJsonAsync($"/api/User/{OtherRegularUserId}", new { managerID = RegularUserId }))
            .EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.OK, (await lead.GetAsync($"/api/User/{OtherRegularUserId}")).StatusCode);
    }

    [Fact]
    public async Task An_unknown_id_is_403_without_Users_View_and_404_with_it()
    {
        using var user = await CreateUserClientAsync();
        using var manager = await CreateManagerClientAsync();

        // Answering 404 here would tell anyone which ids exist.
        Assert.Equal(HttpStatusCode.Forbidden, (await user.GetAsync("/api/User/999999")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await manager.GetAsync("/api/User/999999")).StatusCode);
    }
}
