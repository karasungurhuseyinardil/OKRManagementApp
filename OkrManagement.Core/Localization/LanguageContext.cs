namespace OkrManagement.Core.Localization
{
    /// <summary>
    /// Holds the requested language for one request. Background work never sets
    /// it, so it answers with the default there.
    /// </summary>
    public class LanguageContext : ILanguageContext
    {
        public string Language { get; private set; } = AppLanguage.Default;

        public void Use(string? requested) => Language = AppLanguage.Normalize(requested);
    }
}
