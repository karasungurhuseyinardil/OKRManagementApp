using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OkrManagement.Business.Abstract;
using OkrManagement.DataAccess.Concrete.Context;

namespace OkrManagement.Tests;

/// <summary>Opening many accounts from one Excel list: all of them, or none.</summary>
public class UserImportTests : ApiTestBase, IClassFixture<MailCapturingApiFactory>
{
    private static readonly string[] Headers =
        ["Ad *", "Soyad *", "E-posta *", "Departman", "Yönetici e-postası", "Rol", "İşe başlama tarihi", "Departmanı yönetir"];

    private readonly MailCapturingApiFactory _factory;

    public UserImportTests(MailCapturingApiFactory factory) : base(factory)
    {
        _factory = factory;
    }

    internal static byte[] Workbook(params object?[][] rows)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Kullanıcılar");

        for (var c = 0; c < Headers.Length; c++) sheet.Cell(1, c + 1).Value = Headers[c];

        for (var r = 0; r < rows.Length; r++)
        {
            for (var c = 0; c < rows[r].Length; c++)
            {
                sheet.Cell(r + 2, c + 1).Value = rows[r][c] switch
                {
                    null => Blank.Value,
                    DateTime d => d,
                    var v => v.ToString(),
                };
            }
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    internal static async Task<HttpResponseMessage> UploadAsync(HttpClient client, byte[] file, bool dryRun = false)
    {
        using var content = new MultipartFormDataContent();
        var part = new ByteArrayContent(file);
        part.Headers.ContentType = new MediaTypeHeaderValue(
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        content.Add(part, "file", "users.xlsx");

        return await client.PostAsync($"/api/User/import?dryRun={dryRun.ToString().ToLowerInvariant()}", content);
    }

    private static async Task<JsonElement> DataAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");

    private static async Task<JsonElement?> FindUserAsync(HttpClient client, string email)
    {
        var page = await client.GetFromJsonAsync<JsonElement>($"/api/User/all?search={Uri.EscapeDataString(email)}");
        foreach (var user in page.GetProperty("data").GetProperty("items").EnumerateArray())
        {
            if (string.Equals(user.GetProperty("emailAddress").GetString(), email, StringComparison.OrdinalIgnoreCase))
                return user;
        }

        return null;
    }

    [Fact]
    public async Task The_template_lists_the_columns_and_the_companys_departments()
    {
        using var admin = await CreateAdminClientAsync();

        var response = await admin.GetAsync("/api/User/import/template");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            response.Content.Headers.ContentType?.MediaType);

        using var workbook = new XLWorkbook(await response.Content.ReadAsStreamAsync());
        var sheet = workbook.Worksheet("Kullanıcılar");
        Assert.Equal("Ad *", sheet.Cell(1, 1).GetString());
        Assert.Equal("E-posta *", sheet.Cell(1, 3).GetString());

        var departments = workbook.Worksheet("Listeler").Column(1).CellsUsed().Skip(1)
            .Select(c => c.GetString()).ToList();
        Assert.Contains("Engineering", departments);
    }

    [Fact]
    public async Task A_dry_run_checks_the_file_and_creates_nobody()
    {
        using var admin = await CreateAdminClientAsync();

        var response = await UploadAsync(admin, Workbook(
            ["Deneme", "Kuru", "dry.run@import.test", "Engineering", "", "", ""]), dryRun: true);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var data = await DataAsync(response);
        Assert.True(data.GetProperty("dryRun").GetBoolean());
        Assert.Equal(1, data.GetProperty("rowCount").GetInt32());
        Assert.Equal(0, data.GetProperty("createdCount").GetInt32());
        Assert.Null(await FindUserAsync(admin, "dry.run@import.test"));
    }

    [Fact]
    public async Task One_bad_row_stops_the_whole_file_and_every_problem_is_named()
    {
        using var admin = await CreateAdminClientAsync();

        var response = await UploadAsync(admin, Workbook(
            ["İyi", "Satır", "good.row@import.test", "", "", "", ""],
            ["", "Adsız", "noname@import.test", "", "", "", ""],
            ["Kötü", "Posta", "not-an-email", "", "", "", ""],
            ["Var", "Olan", "user@example.com", "", "", "", ""],
            ["Tekrar", "Eden", "good.row@import.test", "", "", "", ""],
            ["Yanlış", "Birim", "wrong.dept@import.test", "Uzay Ajansı", "", "", ""],
            ["Döngü", "Bir", "loop.a@import.test", "", "loop.b@import.test", "", ""],
            ["Döngü", "İki", "loop.b@import.test", "", "loop.a@import.test", "", ""],
            ["Kayıp", "Yönetici", "lost@import.test", "", "nobody@import.test", "", ""],
            ["Tarih", "Bozuk", "bad.date@import.test", "", "", "", "31.31.2027"],
            ["Rol", "Yok", "bad.role@import.test", "", "", "Kral", ""],
            ["Baş", "Belirsiz", "head.maybe@import.test", "QA", "", "", "", "Belki"],
            ["Baş", "Birimsiz", "head.nodept@import.test", "", "", "", "", "Evet"],
            ["Baş", "Bir", "head.one@import.test", "QA", "", "Manager", "", "evet"],
            ["Baş", "İki", "head.two@import.test", "QA", "", "Manager", "", "x"]));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);

        var errors = (await DataAsync(response)).GetProperty("errors").EnumerateArray()
            .Select(e => (Row: e.GetProperty("row").GetInt32(), Column: e.GetProperty("column").GetString()))
            .ToList();

        Assert.Contains((3, "Ad"), errors);
        Assert.Contains((4, "E-posta"), errors);
        Assert.Contains((5, "E-posta"), errors);
        Assert.Contains((6, "E-posta"), errors);
        Assert.Contains((7, "Departman"), errors);
        Assert.Contains((8, "Yönetici e-postası"), errors);
        Assert.Contains((9, "Yönetici e-postası"), errors);
        Assert.Contains((10, "Yönetici e-postası"), errors);
        Assert.Contains((11, "İşe başlama tarihi"), errors);
        Assert.Contains((12, "Rol"), errors);
        Assert.Contains((13, "Departmanı yönetir"), errors);
        Assert.Contains((14, "Departmanı yönetir"), errors);
        Assert.DoesNotContain(errors, e => e.Row == 15);
        Assert.Contains((16, "Departmanı yönetir"), errors);
        Assert.DoesNotContain(errors, e => e.Row == 2);

        Assert.Null(await FindUserAsync(admin, "good.row@import.test"));
    }

    [Fact]
    public async Task A_good_file_creates_everyone_with_their_managers_and_invites_them()
    {
        using var admin = await CreateAdminClientAsync();

        var response = await UploadAsync(admin, Workbook(
            ["Ece", "Lider", "ece.lider@import.test", "Engineering", "manager@example.com", "Manager", new DateTime(2027, 1, 4), "Evet"],
            ["Can", "Uzman", "can.uzman@import.test", "Engineering", "ece.lider@import.test", "", "2027-02-01"],
            ["Deniz", "Uzman", "deniz.uzman@import.test", "qa", "ece.lider@import.test", "kullanıcı", ""]));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var data = await DataAsync(response);
        Assert.Equal(3, data.GetProperty("createdCount").GetInt32());

        var lead = await FindUserAsync(admin, "ece.lider@import.test");
        var specialist = await FindUserAsync(admin, "can.uzman@import.test");
        var other = await FindUserAsync(admin, "deniz.uzman@import.test");
        Assert.NotNull(lead);
        Assert.NotNull(specialist);
        Assert.NotNull(other);

        Assert.Equal(ManagerUserId, lead.Value.GetProperty("managerId").GetInt32());
        Assert.Equal(lead.Value.GetProperty("id").GetInt32(), specialist.Value.GetProperty("managerId").GetInt32());
        Assert.Equal("QA", other.Value.GetProperty("departmentName").GetString());
        Assert.Contains("Manager", lead.Value.GetProperty("role").EnumerateArray().Select(r => r.GetString()));
        Assert.Equal(new DateTime(2027, 2, 1), specialist.Value.GetProperty("startWorkDate").GetDateTime().Date);

        // Ece now runs Engineering.
        var departments = (await admin.GetFromJsonAsync<JsonElement>("/api/Department")).GetProperty("data");
        var engineering = departments.EnumerateArray().Single(d => d.GetProperty("name").GetString() == "Engineering");
        Assert.Equal(lead.Value.GetProperty("id").GetInt32(), engineering.GetProperty("departmentManagerId").GetInt32());

        // The invitation goes out in the background; its link sets the first password.
        EmailMessage? invite = null;
        for (var i = 0; i < 100 && invite is null; i++)
        {
            invite = _factory.Mail.Sent.FirstOrDefault(m => m.To == "can.uzman@import.test");
            if (invite is null) await Task.Delay(50);
        }

        Assert.NotNull(invite);

        using var anonymous = CreateClient();
        var reset = await anonymous.PostAsJsonAsync("/api/Auth/reset-password",
            new { token = ResetMail.TokenFrom(invite!), newPassword = "Imported-user-pass-1" });
        Assert.Equal(HttpStatusCode.OK, reset.StatusCode);

        await LoginAsync("can.uzman@import.test", "Imported-user-pass-1");
    }

    [Fact]
    public async Task An_address_used_in_another_company_is_already_taken()
    {
        using var admin = await CreateAdminClientAsync();

        var created = await admin.PostAsJsonAsync("/api/Company", new { name = "Import Other Co" });
        created.EnsureSuccessStatusCode();
        var companyId = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        admin.DefaultRequestHeaders.Add("X-Company-Id", companyId.ToString());

        var response = await UploadAsync(admin, Workbook(["Aynı", "Adres", "user@example.com", "", "", "", ""]));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task Someone_without_the_right_to_add_users_cannot_import()
    {
        using var user = await CreateUserClientAsync();

        var response = await UploadAsync(user, Workbook(["Yetki", "Yok", "no.right@import.test", "", "", "", ""]));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await user.GetAsync("/api/User/import/template")).StatusCode);
    }

    [Fact]
    public async Task A_file_that_is_not_a_workbook_is_refused()
    {
        using var admin = await CreateAdminClientAsync();

        var response = await UploadAsync(admin, "this is not excel"u8.ToArray());

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }
}

/// <summary>
/// Stands in for the sender's signal and notes, each time the sender would be
/// woken, how many invitations another connection can see at that moment.
/// </summary>
public class WatchedSignalApiFactory : MailCapturingApiFactory
{
    public List<int> VisibleWhenWoken { get; } = [];

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IInviteSignal>();
            services.AddSingleton<IInviteSignal>(provider =>
                new WatchedSignal(provider.GetRequiredService<IServiceScopeFactory>(), VisibleWhenWoken));
        });
    }

    private sealed class WatchedSignal(IServiceScopeFactory scopes, List<int> visible) : IInviteSignal
    {
        public void Notify()
        {
            using var scope = scopes.CreateScope();
            visible.Add(scope.ServiceProvider.GetRequiredService<OkrManagementContext>().UserInvites.Count());
        }

        // The sender looks once at start-up and then sleeps, so it changes nothing here.
        public Task WaitAsync(TimeSpan timeout, CancellationToken cancellationToken) =>
            Task.Delay(Timeout.Infinite, cancellationToken);
    }
}

public class ImportSignalTests(WatchedSignalApiFactory factory) : ApiTestBase(factory), IClassFixture<WatchedSignalApiFactory>
{
    [Fact]
    public async Task The_sender_is_woken_only_once_the_invitations_are_committed()
    {
        using var admin = await CreateAdminClientAsync();

        var response = await UserImportTests.UploadAsync(admin, UserImportTests.Workbook(
            ["Bir", "Kişi", "one@signal.test", "", "", "", ""],
            ["İki", "Kişi", "two@signal.test", "", "", "", ""]));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        // Woken earlier, it would find nothing due and go back to sleep for minutes.
        Assert.Equal([2], factory.VisibleWhenWoken);
    }
}
