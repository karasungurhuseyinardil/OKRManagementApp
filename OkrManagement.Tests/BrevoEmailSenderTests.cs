using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Options;
using OkrManagement.Api.Services.Email;
using OkrManagement.Business.Abstract;

namespace OkrManagement.Tests;

/// <summary>What goes over the wire to Brevo, without calling Brevo.</summary>
public class BrevoEmailSenderTests
{
    private sealed class RecordingHandler(HttpStatusCode status, string body = "{\"messageId\":\"<1@relay>\"}")
        : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }
        public string? Content { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            Content = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(status) { Content = new StringContent(body) };
        }
    }

    private static BrevoEmailSender Sender(RecordingHandler handler, string from) =>
        new(new HttpClient(handler), Options.Create(new EmailOptions
        {
            Provider = "Brevo",
            From = from,
            Brevo = new EmailOptions.BrevoSettings { ApiKey = "xkeysib-test" }
        }));

    [Fact]
    public async Task Posts_the_message_with_the_key_and_a_named_sender()
    {
        var handler = new RecordingHandler(HttpStatusCode.Created);

        await Sender(handler, "OKR Management <me@example.com>")
            .SendAsync(new EmailMessage("ada@example.com", "Reset", "Open the link"));

        Assert.Equal(HttpMethod.Post, handler.Request!.Method);
        Assert.Equal(BrevoEmailSender.Endpoint, handler.Request.RequestUri!.ToString());
        Assert.Equal("xkeysib-test", handler.Request.Headers.GetValues("api-key").Single());

        using var json = JsonDocument.Parse(handler.Content!);
        var root = json.RootElement;
        Assert.Equal("me@example.com", root.GetProperty("sender").GetProperty("email").GetString());
        Assert.Equal("OKR Management", root.GetProperty("sender").GetProperty("name").GetString());
        Assert.Equal("ada@example.com", root.GetProperty("to")[0].GetProperty("email").GetString());
        Assert.Equal("Reset", root.GetProperty("subject").GetString());
        Assert.Equal("Open the link", root.GetProperty("textContent").GetString());
    }

    [Fact]
    public async Task A_bare_address_sends_no_name()
    {
        var handler = new RecordingHandler(HttpStatusCode.Created);

        await Sender(handler, "me@example.com").SendAsync(new EmailMessage("ada@example.com", "s", "b"));

        using var json = JsonDocument.Parse(handler.Content!);
        Assert.False(json.RootElement.GetProperty("sender").TryGetProperty("name", out _));
    }

    [Fact]
    public async Task A_refusal_is_an_error_with_Brevos_reason()
    {
        var handler = new RecordingHandler(HttpStatusCode.BadRequest, "{\"code\":\"invalid_parameter\"}");

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Sender(handler, "me@example.com").SendAsync(new EmailMessage("ada@example.com", "s", "b")));

        Assert.Contains("400", error.Message);
        Assert.Contains("invalid_parameter", error.Message);
    }
}
