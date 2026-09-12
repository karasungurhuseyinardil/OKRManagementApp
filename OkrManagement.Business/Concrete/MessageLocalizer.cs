using System.Globalization;
using OkrManagement.Business.Constants;
using OkrManagement.Core.Localization;

namespace OkrManagement.Business.Concrete
{
    /// <summary>
    /// Renders message keys through <see cref="MessageCatalog"/>. Numbers and
    /// dates inside a message follow the same language as the words around
    /// them, so a Turkish sentence does not carry an English date.
    /// </summary>
    public class MessageLocalizer : IMessageLocalizer
    {
        private static readonly CultureInfo TurkishCulture = CultureInfo.GetCultureInfo("tr-TR");
        private static readonly CultureInfo EnglishCulture = CultureInfo.GetCultureInfo("en-US");

        private readonly ILanguageContext _languageContext;

        public MessageLocalizer(ILanguageContext languageContext)
        {
            _languageContext = languageContext;
        }

        public string Render(string? key, IReadOnlyList<object?>? args = null, string? language = null)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return string.Empty;
            }

            var resolved = language is null
                ? _languageContext.Language
                : AppLanguage.Normalize(language);

            // An unknown key is handed back as it came in: a missing translation
            // then reads as the key rather than as an empty message.
            var template = MessageCatalog.Entries.TryGetValue(key, out var entry)
                ? entry.For(resolved)
                : key;

            if (args is null || args.Count == 0)
            {
                return template;
            }

            var culture = resolved == AppLanguage.English ? EnglishCulture : TurkishCulture;

            try
            {
                return string.Format(culture, template, [.. args]);
            }
            catch (FormatException)
            {
                // The wording and its arguments disagree. Saying something is
                // better than failing the request over its own message.
                return template;
            }
        }
    }
}
