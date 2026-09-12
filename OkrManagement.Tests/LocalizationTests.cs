using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace OkrManagement.Tests;

/// <summary>
/// What a person reads has to follow the language they picked - the message on
/// a refused request, the wording of a field error, and the rows that were
/// stored before they opened the page.
/// </summary>
public class LocalizationTests : ApiTestBase
{
    public LocalizationTests(OkrApiFactory factory) : base(factory)
    {
    }

    private static void AskFor(HttpClient client, string language)
    {
        client.DefaultRequestHeaders.Remove("Accept-Language");
        client.DefaultRequestHeaders.Add("Accept-Language", language);
    }

    private static async Task<string?> ReadMessageAsync(HttpResponseMessage response) =>
        (await ReadAsync<JsonElement>(response)).GetProperty("message").GetString();

    private static async Task<JsonElement> ReadPageAsync(HttpClient client, string url)
    {
        var response = await client.GetAsync(url);
        response.EnsureSuccessStatusCode();

        return (await ReadAsync<JsonElement>(response)).GetProperty("data");
    }

    [Fact]
    public async Task A_refusal_is_worded_in_the_language_the_request_asks_for()
    {
        using var client = Factory.CreateClient();

        var wrongPassword = new { email = "admin@example.com", password = "not-the-password" };

        AskFor(client, "tr");
        var turkish = await client.PostAsJsonAsync("/api/Auth/login", wrongPassword);
        Assert.Equal(HttpStatusCode.Unauthorized, turkish.StatusCode);
        Assert.Equal("E-posta adresi veya şifre hatalı.", await ReadMessageAsync(turkish));

        AskFor(client, "en-GB");
        var english = await client.PostAsJsonAsync("/api/Auth/login", wrongPassword);
        Assert.Equal(HttpStatusCode.Unauthorized, english.StatusCode);
        Assert.Equal("Wrong e-mail address or password.", await ReadMessageAsync(english));
    }

    [Fact]
    public async Task A_request_that_says_nothing_is_answered_in_Turkish()
    {
        using var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/Auth/login", new
        {
            email = "admin@example.com",
            password = "not-the-password"
        });

        Assert.Equal("E-posta adresi veya şifre hatalı.", await ReadMessageAsync(response));
    }

    [Fact]
    public async Task A_refused_field_is_worded_in_the_same_language()
    {
        using var client = await CreateAdminClientAsync();

        AskFor(client, "en");

        // No name at all: the rule refuses it and names the field.
        var response = await client.PostAsJsonAsync("/api/Department", new { name = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await ReadAsync<JsonElement>(response);

        Assert.Equal("Check the details you entered.", body.GetProperty("message").GetString());

        var errors = body.GetProperty("errors").EnumerateObject()
            .SelectMany(field => field.Value.EnumerateArray().Select(message => message.GetString()))
            .ToList();

        Assert.Contains("Name cannot be empty.", errors);
    }

    [Fact]
    public async Task A_stored_notification_is_read_in_the_reader_s_language()
    {
        using var manager = await CreateManagerClientAsync();
        using var receiver = await CreateUserClientAsync();

        var keyResultId = await CreateKeyResultAsync(manager, ManagerUserId, "Localized notice");

        (await manager.PostAsJsonAsync("/api/Suggestion/add", new
        {
            keyResultId,
            senderId = ManagerUserId,
            receiverIds = new[] { RegularUserId }
        })).EnsureSuccessStatusCode();

        // Same row, two readings: the notification keeps the key and its values,
        // not a finished sentence.
        AskFor(receiver, "tr");
        Assert.Contains("Size yeni bir OKR önerisi geldi: Localized notice",
            await MessagesAsync(receiver));

        AskFor(receiver, "en");
        Assert.Contains("You have a new OKR suggestion: Localized notice",
            await MessagesAsync(receiver));

        static async Task<List<string?>> MessagesAsync(HttpClient client)
        {
            var response = await client.GetAsync("/api/Notification");
            response.EnsureSuccessStatusCode();

            // This endpoint answers with the bare list, no envelope.
            var body = await ReadAsync<JsonElement>(response);

            return [.. body.EnumerateArray()
                .Select(entry => entry.GetProperty("message").GetString())];
        }
    }

    [Fact]
    public async Task An_audit_entry_is_read_in_the_reader_s_language()
    {
        using var admin = await CreateAdminClientAsync();

        (await admin.PutAsJsonAsync($"/api/User/{OtherRegularUserId}", new
        {
            isActive = false
        })).EnsureSuccessStatusCode();

        AskFor(admin, "en");

        var page = await ReadPageAsync(admin, "/api/AuditLog?action=UserDeactivated");
        var entry = page.GetProperty("items").EnumerateArray().First();

        Assert.Equal("User deactivated", entry.GetProperty("actionName").GetString());
        Assert.Equal("User deactivated: test@example.com", entry.GetProperty("summary").GetString());
    }

    [Fact]
    public async Task The_exported_report_carries_its_header_in_the_asked_language()
    {
        using var admin = await CreateAdminClientAsync();

        var periods = await ReadAsync<List<JsonElement>>(await admin.GetAsync("/api/Period")) ?? [];
        var periodId = periods.First(p => p.GetProperty("isCurrent").GetBoolean())
            .GetProperty("id").GetInt32();

        AskFor(admin, "en");

        var response = await admin.GetAsync($"/api/Report/period/{periodId}/export");
        response.EnsureSuccessStatusCode();

        var csv = Encoding.UTF8.GetString(await response.Content.ReadAsByteArrayAsync());
        var header = csv.Split("\n", StringSplitOptions.None)[0];

        // The file is read by the person who asked for it, so its header and its
        // total line follow the same language as the screen they asked from.
        Assert.Contains("Department", header);
        Assert.Contains("Average progress", header);
        Assert.DoesNotContain("Departman", header);
        Assert.Contains("TOTAL", csv);
    }

    [Fact]
    public async Task An_audit_search_finds_a_row_in_either_language()
    {
        using var admin = await CreateAdminClientAsync();

        (await admin.PutAsJsonAsync($"/api/User/{OtherRegularUserId}", new
        {
            isActive = false
        })).EnsureSuccessStatusCode();

        // The row folds in both wordings, so whichever language the person
        // searching is thinking in reaches it.
        foreach (var term in new[] { "pasife", "deactivated" })
        {
            var page = await ReadPageAsync(admin, $"/api/AuditLog?search={term}");

            Assert.NotEmpty(page.GetProperty("items").EnumerateArray());
        }
    }
}
