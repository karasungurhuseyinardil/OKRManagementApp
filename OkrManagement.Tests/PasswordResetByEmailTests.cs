using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OkrManagement.Business.Abstract;

namespace OkrManagement.Tests;

/// <summary>Keeps what would have been e-mailed, so a test can follow the link.</summary>
public sealed class CapturingEmailSender : IEmailSender
{
    private int _failures;

    public ConcurrentQueue<EmailMessage> Sent { get; } = new();

    /// <summary>The next <paramref name="count"/> sends throw, as a provider outage would.</summary>
    public void FailNext(int count) => Interlocked.Exchange(ref _failures, count);

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        if (Interlocked.Decrement(ref _failures) >= 0)
        {
            throw new InvalidOperationException("The mail provider is down.");
        }

        Interlocked.Exchange(ref _failures, 0);
        Sent.Enqueue(message);
        return Task.CompletedTask;
    }
}

/// <summary>An API whose reset e-mails land in <see cref="Mail"/>.</summary>
public class MailCapturingApiFactory : OkrApiFactory
{
    public CapturingEmailSender Mail { get; } = new();

    protected virtual string CooldownSeconds => "0";
    protected virtual string RequestsPerWindow => "1000";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("PasswordReset:ResetUrl", "https://okr.test/reset-password");
        builder.UseSetting("PasswordReset:ResendCooldownSeconds", CooldownSeconds);
        builder.UseSetting("PasswordReset:RequestsPerWindow", RequestsPerWindow);
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(Mail);
        });
    }
}

public class CooldownApiFactory : MailCapturingApiFactory
{
    protected override string CooldownSeconds => "60";
}

public class RateLimitedApiFactory : MailCapturingApiFactory
{
    protected override string RequestsPerWindow => "3";
}

internal static class ResetMail
{
    private static readonly Regex TokenPattern = new(@"token=([^\s&]+)", RegexOptions.Compiled);

    public static string TokenFrom(EmailMessage message) =>
        Uri.UnescapeDataString(TokenPattern.Match(message.Body).Groups[1].Value);
}

public class PasswordResetByEmailTests(MailCapturingApiFactory factory) : IClassFixture<MailCapturingApiFactory>
{
    private const string Email = "user@example.com";

    private async Task<HttpResponseMessage> AskAsync(string email)
    {
        using var client = factory.CreateClient();
        return await client.PostAsJsonAsync("/api/Auth/forgot-password", new { email });
    }

    private async Task<HttpResponseMessage> ResetAsync(string token, string newPassword)
    {
        using var client = factory.CreateClient();
        return await client.PostAsJsonAsync("/api/Auth/reset-password", new { token, newPassword });
    }

    private async Task<HttpStatusCode> LoginAsync(string password)
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/Auth/login", new { email = Email, password });
        return response.StatusCode;
    }

    private EmailMessage LastMailTo(string address) =>
        factory.Mail.Sent.Last(m => m.To.Equals(address, StringComparison.OrdinalIgnoreCase));

    [Fact]
    public async Task An_unknown_address_gets_the_same_answer_and_no_mail()
    {
        var before = factory.Mail.Sent.Count;

        var response = await AskAsync("nobody@example.com");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(before, factory.Mail.Sent.Count);
    }

    [Fact]
    public async Task A_malformed_address_is_refused()
    {
        var response = await AskAsync("not-an-address");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task The_link_sets_a_new_password_once_and_ends_the_old_one()
    {
        // Case and spaces as a person might type them.
        var asked = await AskAsync("  User@Example.com ");
        Assert.Equal(HttpStatusCode.OK, asked.StatusCode);

        var mail = LastMailTo(Email);
        Assert.Contains("https://okr.test/reset-password?token=", mail.Body);
        var token = ResetMail.TokenFrom(mail);

        var reset = await ResetAsync(token, "a-brand-new-password");
        Assert.Equal(HttpStatusCode.OK, reset.StatusCode);

        Assert.Equal(HttpStatusCode.OK, await LoginAsync("a-brand-new-password"));
        Assert.Equal(HttpStatusCode.Unauthorized, await LoginAsync(OkrApiFactory.SeedPassword));

        var again = await ResetAsync(token, "yet-another-password");
        Assert.Equal(HttpStatusCode.BadRequest, again.StatusCode);
    }

    [Fact]
    public async Task Asking_again_retires_the_older_link()
    {
        await AskAsync("manager@example.com");
        var first = ResetMail.TokenFrom(LastMailTo("manager@example.com"));

        await AskAsync("manager@example.com");
        var second = ResetMail.TokenFrom(LastMailTo("manager@example.com"));

        Assert.NotEqual(first, second);
        Assert.Equal(HttpStatusCode.BadRequest, (await ResetAsync(first, "a-brand-new-password")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await ResetAsync(second, "a-brand-new-password")).StatusCode);
    }

    [Fact]
    public async Task A_made_up_token_is_refused()
    {
        var response = await ResetAsync("made-up-token", "a-brand-new-password");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_short_password_is_refused()
    {
        await AskAsync("test@example.com");
        var token = ResetMail.TokenFrom(LastMailTo("test@example.com"));

        var response = await ResetAsync(token, "short");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}

public class PasswordResetCooldownTests(CooldownApiFactory factory) : IClassFixture<CooldownApiFactory>
{
    [Fact]
    public async Task A_second_request_within_the_cooldown_sends_nothing()
    {
        using var client = factory.CreateClient();

        await client.PostAsJsonAsync("/api/Auth/forgot-password", new { email = "user@example.com" });
        var second = await client.PostAsJsonAsync("/api/Auth/forgot-password", new { email = "user@example.com" });

        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Single(factory.Mail.Sent);
    }
}

public class PasswordResetRateLimitTests(RateLimitedApiFactory factory) : IClassFixture<RateLimitedApiFactory>
{
    [Fact]
    public async Task Requests_past_the_limit_are_turned_away()
    {
        using var client = factory.CreateClient();

        for (var i = 0; i < 3; i++)
        {
            var allowed = await client.PostAsJsonAsync("/api/Auth/forgot-password", new { email = "nobody@example.com" });
            Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
        }

        var refused = await client.PostAsJsonAsync("/api/Auth/forgot-password", new { email = "nobody@example.com" });

        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
    }
}
