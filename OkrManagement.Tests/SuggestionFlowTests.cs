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

    [Fact]
    public async Task A_regular_user_cannot_hand_out_work()
    {
        using var sender = await CreateUserClientAsync();

        var keyResultId = await CreateKeyResultAsync(sender, RegularUserId, "Not a team lead");

        var response = await sender.PostAsJsonAsync("/api/Suggestion/add", new
        {
            keyResultId,
            senderId = RegularUserId,
            receiverIds = new[] { OtherRegularUserId }
        });

        // Stopped at the endpoint: TeamOKRs.Add is not in the User role.
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Only_your_own_key_result_can_be_suggested()
    {
        using var manager = await CreateManagerClientAsync();
        using var owner = await CreateUserClientAsync();

        var keyResultId = await CreateKeyResultAsync(owner, RegularUserId, "Someone else's work");

        var response = await manager.PostAsJsonAsync("/api/Suggestion/add", new
        {
            keyResultId,
            senderId = ManagerUserId,
            receiverIds = new[] { OtherRegularUserId }
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task An_unknown_key_result_answers_404()
    {
        using var manager = await CreateManagerClientAsync();

        var response = await manager.PostAsJsonAsync("/api/Suggestion/add", new
        {
            keyResultId = 999999,
            senderId = ManagerUserId,
            receiverIds = new[] { RegularUserId }
        });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task A_suggestion_needs_a_real_receiver_other_than_the_sender()
    {
        using var manager = await CreateManagerClientAsync();

        var keyResultId = await CreateKeyResultAsync(manager, ManagerUserId, "Nobody to send to");

        var toSelf = await manager.PostAsJsonAsync("/api/Suggestion/add", new
        {
            keyResultId,
            senderId = ManagerUserId,
            receiverIds = new[] { ManagerUserId }
        });
        Assert.Equal(HttpStatusCode.BadRequest, toSelf.StatusCode);

        var toNobody = await manager.PostAsJsonAsync("/api/Suggestion/add", new
        {
            keyResultId,
            senderId = ManagerUserId,
            receiverIds = new[] { 999999 }
        });
        Assert.Equal(HttpStatusCode.NotFound, toNobody.StatusCode);
    }

    [Fact]
    public async Task A_suggestion_is_accepted_once()
    {
        using var manager = await CreateManagerClientAsync();
        using var receiver = await CreateUserClientAsync();

        var keyResultId = await CreateKeyResultAsync(manager, ManagerUserId, "Accepted once");

        (await manager.PostAsJsonAsync("/api/Suggestion/add", new
        {
            keyResultId,
            senderId = ManagerUserId,
            receiverIds = new[] { RegularUserId }
        })).EnsureSuccessStatusCode();

        var suggestionId = await FindSuggestionIdAsync(receiver, "Accepted once");

        (await receiver.PostAsync($"/api/Suggestion/approve/{suggestionId}", null)).EnsureSuccessStatusCode();

        var again = await receiver.PostAsync($"/api/Suggestion/approve/{suggestionId}", null);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);

        var decline = await receiver.DeleteAsync($"/api/Suggestion/{suggestionId}");
        Assert.Equal(HttpStatusCode.Conflict, decline.StatusCode);

        var objectives = await ReadAsync<List<JsonElement>>(
            await receiver.GetAsync($"/api/OkrObjective/{RegularUserId}"));
        Assert.NotNull(objectives);
        Assert.Single(objectives, o => o.GetProperty("title").GetString() == "Accepted once");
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
