using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace OkrManagement.Tests;

/// <summary>
/// A suggestion is a key result offered to someone. Only its receiver decides
/// on it, and the sender is whoever holds the token.
/// </summary>
public class SuggestionFlowTests : ApiTestBase
{
    public SuggestionFlowTests(OkrApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task A_suggestion_records_the_caller_as_sender_not_the_body()
    {
        using var manager = await CreateManagerClientAsync();
        using var receiver = await CreateUserClientAsync();

        var keyResultId = await CreateKeyResultAsync(manager, ManagerUserId, "Sender check");

        var assign = await manager.PostAsJsonAsync("/api/Suggestion/add", new
        {
            keyResultId,
            senderId = AdminUserId, // spoofed
            receiverIds = new[] { RegularUserId }
        });
        assign.EnsureSuccessStatusCode();

        var inbox = await ReadAsync<List<JsonElement>>(
            await receiver.GetAsync($"/api/Suggestion/{RegularUserId}"));

        Assert.NotNull(inbox);
        var suggestion = Assert.Single(inbox, s => s.GetProperty("keyResultTitle").GetString() == "Sender check");
        Assert.Equal("John Manager", suggestion.GetProperty("senderFullName").GetString());
    }

    [Fact]
    public async Task Only_the_receiver_or_an_elevated_caller_may_approve()
    {
        using var manager = await CreateManagerClientAsync();
        using var receiver = await CreateUserClientAsync();
        using var stranger = await CreateOtherUserClientAsync();

        var keyResultId = await CreateKeyResultAsync(manager, ManagerUserId, "Approval check");

        var assign = await manager.PostAsJsonAsync("/api/Suggestion/add", new
        {
            keyResultId,
            senderId = ManagerUserId,
            receiverIds = new[] { RegularUserId }
        });
        assign.EnsureSuccessStatusCode();

        var suggestionId = await FindSuggestionIdAsync(receiver, "Approval check");

        var byStranger = await stranger.PostAsync($"/api/Suggestion/approve/{suggestionId}", null);
        Assert.Equal(HttpStatusCode.Forbidden, byStranger.StatusCode);

        var byReceiver = await receiver.PostAsync($"/api/Suggestion/approve/{suggestionId}", null);
        Assert.Equal(HttpStatusCode.OK, byReceiver.StatusCode);
    }

    [Fact]
    public async Task Approving_a_suggestion_turns_it_into_an_objective_and_empties_it_from_the_inbox()
    {
        using var manager = await CreateManagerClientAsync();
        using var receiver = await CreateUserClientAsync();

        var keyResultId = await CreateKeyResultAsync(manager, ManagerUserId, "Becomes an objective");

        var assign = await manager.PostAsJsonAsync("/api/Suggestion/add", new
        {
            keyResultId,
            senderId = ManagerUserId,
            receiverIds = new[] { RegularUserId }
        });
        assign.EnsureSuccessStatusCode();

        var suggestionId = await FindSuggestionIdAsync(receiver, "Becomes an objective");
        (await receiver.PostAsync($"/api/Suggestion/approve/{suggestionId}", null)).EnsureSuccessStatusCode();

        var objectives = await ReadAsync<List<JsonElement>>(
            await receiver.GetAsync($"/api/OkrObjective/{RegularUserId}"));
        Assert.NotNull(objectives);
        Assert.Contains(objectives, o => o.GetProperty("title").GetString() == "Becomes an objective");

        var inbox = await ReadAsync<List<JsonElement>>(
            await receiver.GetAsync($"/api/Suggestion/{RegularUserId}"));
        Assert.NotNull(inbox);
        Assert.DoesNotContain(inbox, s => s.GetProperty("suggestionId").GetInt32() == suggestionId);
    }

    [Fact]
    public async Task A_stranger_cannot_decline_someone_elses_suggestion()
    {
        using var manager = await CreateManagerClientAsync();
        using var receiver = await CreateUserClientAsync();
        using var stranger = await CreateOtherUserClientAsync();

        var keyResultId = await CreateKeyResultAsync(manager, ManagerUserId, "Decline check");

        var assign = await manager.PostAsJsonAsync("/api/Suggestion/add", new
        {
            keyResultId,
            senderId = ManagerUserId,
            receiverIds = new[] { RegularUserId }
        });
        assign.EnsureSuccessStatusCode();

        var suggestionId = await FindSuggestionIdAsync(receiver, "Decline check");

        var byStranger = await stranger.DeleteAsync($"/api/Suggestion/{suggestionId}");
        Assert.Equal(HttpStatusCode.Forbidden, byStranger.StatusCode);

        var byReceiver = await receiver.DeleteAsync($"/api/Suggestion/{suggestionId}");
        Assert.Equal(HttpStatusCode.OK, byReceiver.StatusCode);
    }

    private async Task<int> FindSuggestionIdAsync(HttpClient receiver, string keyResultTitle)
    {
        var inbox = await ReadAsync<List<JsonElement>>(
            await receiver.GetAsync($"/api/Suggestion/{RegularUserId}"));

        Assert.NotNull(inbox);
        return inbox.First(s => s.GetProperty("keyResultTitle").GetString() == keyResultTitle)
            .GetProperty("suggestionId").GetInt32();
    }
}
