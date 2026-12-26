using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OkrManagement.Business.Concrete;
using OkrManagement.Common.Security;
using OkrManagement.DataAccess.Concrete.Context;

namespace OkrManagement.Tests;

/// <summary>
/// Signing in: the address is read the way people type it, guessing is slowed
/// down, and a password stored in the old format moves to the new one.
/// </summary>
public class SignInTests : ApiTestBase
{
    public SignInTests(OkrApiFactory factory) : base(factory)
    {
    }

    [Theory]
    [InlineData("Manager@Example.com")]
    [InlineData(" manager@example.com ")]
    public async Task The_address_may_be_typed_in_any_case_and_with_spaces_around_it(string email)
    {
        using var response = await SignInAsync(email, OkrApiFactory.SeedPassword);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Guessing_is_stopped_for_that_account_only()
    {
        for (var i = 0; i < LoginAttemptLimiter.MaxAttempts; i++)
        {
            using var wrong = await SignInAsync("test@example.com", $"guess-{i}");
            Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        }

        // Even the right password, in whatever case the address is typed: a
        // guesser must not learn that this one would have worked.
        using var right = await SignInAsync("Test@example.com", OkrApiFactory.SeedPassword);
        Assert.Equal(HttpStatusCode.TooManyRequests, right.StatusCode);

        using var someoneElse = await SignInAsync("admin@example.com", OkrApiFactory.SeedPassword);
        Assert.Equal(HttpStatusCode.OK, someoneElse.StatusCode);
    }

    [Fact]
    public async Task An_unknown_address_is_stopped_the_same_way()
    {
        for (var i = 0; i < LoginAttemptLimiter.MaxAttempts; i++)
        {
            (await SignInAsync("nobody@example.com", "guess")).Dispose();
        }

        using var response = await SignInAsync("nobody@example.com", "guess");
        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
    }

    [Fact]
    public async Task Signing_in_starts_the_count_again()
    {
        for (var round = 0; round < 2; round++)
        {
            for (var i = 0; i < LoginAttemptLimiter.MaxAttempts - 1; i++)
            {
                (await SignInAsync("admin@example.com", "typo")).Dispose();
            }

            using var right = await SignInAsync("admin@example.com", OkrApiFactory.SeedPassword);
            Assert.Equal(HttpStatusCode.OK, right.StatusCode);
        }
    }

    [Fact]
    public async Task A_password_in_the_old_format_still_works_and_is_brought_up_to_date()
    {
        const string password = "from-before-the-change";
        using (CreateClient())
        {
            await SetHashAsync(LegacyHash(password));
        }

        using var first = await SignInAsync("user@example.com", password);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        var upgraded = await ReadHashAsync();
        Assert.StartsWith("pbkdf2-sha512$", upgraded);
        Assert.False(PasswordHasher.NeedsRehash(upgraded));

        using var second = await SignInAsync("user@example.com", password);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
    }

    [Fact]
    public void A_hash_matches_its_own_password_only()
    {
        var hash = PasswordHasher.Hash("correct horse");

        Assert.True(PasswordHasher.Verify("correct horse", hash));
        Assert.False(PasswordHasher.Verify("Correct horse", hash));
        Assert.False(PasswordHasher.Verify("", PasswordHasher.Unusable()));
        Assert.False(PasswordHasher.Verify("anything", null));
        Assert.False(PasswordHasher.Verify("anything", "not$a$real$hash"));
    }

    private async Task<HttpResponseMessage> SignInAsync(string email, string password)
    {
        using var client = CreateClient();
        return await client.PostAsJsonAsync("/api/Auth/login", new { email, password });
    }

    private static string LegacyHash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 10_000, HashAlgorithmName.SHA256, 32);
        return $"{Convert.ToBase64String(salt)}:{Convert.ToBase64String(hash)}";
    }

    private async Task SetHashAsync(string hash)
    {
        using var scope = Factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<OkrManagementContext>();
        await context.Users.IgnoreQueryFilters().Where(u => u.Id == RegularUserId)
            .ExecuteUpdateAsync(set => set.SetProperty(u => u.PasswordHash, hash));
    }

    private async Task<string> ReadHashAsync()
    {
        using var scope = Factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<OkrManagementContext>();
        return await context.Users.IgnoreQueryFilters().Where(u => u.Id == RegularUserId)
            .Select(u => u.PasswordHash).SingleAsync();
    }
}
