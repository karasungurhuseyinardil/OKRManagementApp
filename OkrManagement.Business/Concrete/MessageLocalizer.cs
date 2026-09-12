using System.Globalization;
using OkrManagement.Business.Constants;
using OkrManagement.Core.Localization;

namespace OkrManagement.Business.Concrete
{
    /// <summary>
    /// Renders message keys through <see cref="MessageCatalog"/>.
    /// </summary>
    /// <remarks>
    /// Formatting is invariant: the application runs in globalization-invariant
    /// mode, where no named culture exists. A wording that needs a date says how
    /// to write it - "{1:dd.MM.yyyy}" in Turkish, "{1:dd MMM yyyy}" in English -
    /// so the same message reads the same on every machine.
    /// </remarks>
    public class MessageLocalizer : IMessageLocalizer
    {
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

            try
            {
                return string.Format(CultureInfo.InvariantCulture, template, [.. args]);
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
