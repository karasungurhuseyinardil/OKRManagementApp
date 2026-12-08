using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace OkrManagement.Tests;

/// <summary>
/// Shared helpers: signing in as one of the seeded demo users and issuing
/// requests as them. Ids come from <c>DatabaseSeeder</c> and are stable.
/// </summary>
public abstract class ApiTestBase : IClassFixture<OkrApiFactory>
{
    protected const int AdminUserId = 1;
    protected const int ManagerUserId = 2;
    protected const int RegularUserId = 3;
    protected const int OtherRegularUserId = 4;

    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    protected ApiTestBase(OkrApiFactory factory)
    {
        Factory = factory;
    }

    protected OkrApiFactory Factory { get; }

    protected HttpClient CreateClient() => Factory.CreateClient();

    /// <summary>Signs in and returns a client that carries the resulting token.</summary>
    protected async Task<HttpClient> CreateClientAsAsync(string email, string password)
    {
        var token = await LoginAsync(email, password);
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    protected Task<HttpClient> CreateAdminClientAsync() =>
        CreateClientAsAsync("admin@example.com", OkrApiFactory.SeedPassword);

    protected Task<HttpClient> CreateManagerClientAsync() =>
        CreateClientAsAsync("manager@example.com", OkrApiFactory.SeedPassword);

    protected Task<HttpClient> CreateUserClientAsync() =>
        CreateClientAsAsync("user@example.com", OkrApiFactory.SeedPassword);

    protected Task<HttpClient> CreateOtherUserClientAsync() =>
        CreateClientAsAsync("test@example.com", OkrApiFactory.SeedPassword);

    protected async Task<string> LoginAsync(string email, string password)
    {
        using var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/Auth/login", new { email, password });

        response.EnsureSuccessStatusCode();

        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        return payload.GetProperty("token").GetString()!;
    }

    protected static async Task<T?> ReadAsync<T>(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<T>(JsonOptions);

    /// <summary>
    /// Creates an objective owned by the caller and one key result under it,
    /// returning the key result id. Several tests need a record they own.
    /// </summary>
    protected static async Task<int> CreateKeyResultAsync(HttpClient client, int ownerId, string title)
    {
        var objectiveResponse = await client.PostAsJsonAsync("/api/OkrObjective/create", new
        {
            title = $"{title} objective",
            weight = 10,
            createdByUserId = ownerId
        });
        objectiveResponse.EnsureSuccessStatusCode();

        var objectives = await ReadAsync<List<JsonElement>>(
            await client.GetAsync($"/api/OkrObjective/{ownerId}")) ?? [];

        var objectiveId = objectives
            .Last(o => o.GetProperty("title").GetString() == $"{title} objective")
            .GetProperty("id").GetInt32();

        var keyResultResponse = await client.PostAsJsonAsync("/api/KeyResult/create", new
        {
            title,
            targetDate = DateTime.UtcNow.AddMonths(3),
            createdByUserId = ownerId,
            okrObjectiveId = objectiveId
        });
        keyResultResponse.EnsureSuccessStatusCode();

        var created = await ReadAsync<JsonElement>(keyResultResponse);
        return created.GetProperty("data").GetInt32();
    }
}
