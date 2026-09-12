using System.Reflection;
using System.Text.RegularExpressions;
using OkrManagement.Business.Constants;
using OkrManagement.Core.Localization;

namespace OkrManagement.Tests;

/// <summary>
/// The catalog is the only place a message becomes words, so a key without an
/// entry would reach a person as the key itself. These tests are the guard:
/// they fail while a message is missing a wording, not when a user finds it.
/// </summary>
public class MessageCatalogTests
{
    // {0} and {1:dd.MM.yyyy} alike: the position matters, the format does not.
    private static readonly Regex Placeholder = new(@"\{(\d+)(?::[^}]*)?\}", RegexOptions.Compiled);

    /// <summary>Both key classes: results and refused fields are read the same way.</summary>
    private static readonly Type[] KeyHolders = [typeof(Messages), typeof(ValidationMessages), typeof(AuditMessages)];

    private static IEnumerable<string> AllKeys() =>
        KeyHolders
            .SelectMany(holder => holder.GetFields(BindingFlags.Public | BindingFlags.Static))
            .Where(field => field is { IsLiteral: true, FieldType: var type } && type == typeof(string))
            .Select(field => (string)field.GetRawConstantValue()!);

    [Fact]
    public void Every_message_key_has_a_wording_in_both_languages()
    {
        var missing = AllKeys()
            .Where(key => !MessageCatalog.Entries.ContainsKey(key))
            .ToList();

        Assert.Empty(missing);

        foreach (var (key, entry) in MessageCatalog.Entries)
        {
            Assert.False(string.IsNullOrWhiteSpace(entry.Turkish), $"{key} has no Turkish wording.");
            Assert.False(string.IsNullOrWhiteSpace(entry.English), $"{key} has no English wording.");
        }
    }

    [Fact]
    public void A_key_constant_and_its_name_stay_in_step()
    {
        // The value is the key, so a rename cannot leave the lookup behind.
        foreach (var field in KeyHolders.SelectMany(holder =>
                     holder.GetFields(BindingFlags.Public | BindingFlags.Static)))
        {
            Assert.Equal(field.Name, (string)field.GetRawConstantValue()!);
        }
    }

    [Fact]
    public void Both_wordings_of_a_key_take_the_same_placeholders()
    {
        foreach (var (key, entry) in MessageCatalog.Entries)
        {
            var turkish = Placeholders(entry.Turkish);
            var english = Placeholders(entry.English);

            Assert.Equal(turkish, english);
        }

        static IEnumerable<string> Placeholders(string text) =>
            Placeholder.Matches(text).Select(match => match.Groups[1].Value).Distinct().Order();
    }

    [Fact]
    public void Nothing_in_the_catalog_is_only_a_key()
    {
        // A wording equal to its key means the translation was never written.
        foreach (var (key, entry) in MessageCatalog.Entries)
        {
            Assert.NotEqual(key, entry.Turkish);
            Assert.NotEqual(key, entry.English);
        }
    }

    [Theory]
    [InlineData(null, AppLanguage.Default)]
    [InlineData("", AppLanguage.Default)]
    [InlineData("de", AppLanguage.Default)]
    [InlineData("TR", AppLanguage.Turkish)]
    [InlineData("tr-TR", AppLanguage.Turkish)]
    [InlineData("en-GB", AppLanguage.English)]
    [InlineData("de-DE,de;q=0.9,en;q=0.8", AppLanguage.English)]
    public void A_requested_language_is_read_as_one_we_speak(string? requested, string expected)
    {
        Assert.Equal(expected, AppLanguage.Normalize(requested));
    }

    [Fact]
    public void An_english_wording_carries_no_turkish_letters()
    {
        // The cheapest signal that a wording was left in the wrong column.
        var turkish = new[] { 'ç', 'ğ', 'ı', 'ö', 'ş', 'ü', 'Ç', 'Ğ', 'İ', 'Ö', 'Ş', 'Ü' };

        foreach (var (key, entry) in MessageCatalog.Entries)
        {
            var offending = entry.English.Where(turkish.Contains).Distinct().ToArray();

            Assert.True(offending.Length == 0,
                $"{key} reads as Turkish in English: {entry.English}");
        }
    }

    [Fact]
    public void The_two_wordings_of_a_key_actually_differ()
    {
        // Identical wordings are usually ones nobody translated. The exceptions
        // are the words that are the same in both languages.
        string[] sameInBoth = [Messages.CsvPeriod];

        foreach (var (key, entry) in MessageCatalog.Entries)
        {
            if (sameInBoth.Contains(key))
            {
                continue;
            }

            Assert.NotEqual(entry.Turkish, entry.English);
        }
    }

}
