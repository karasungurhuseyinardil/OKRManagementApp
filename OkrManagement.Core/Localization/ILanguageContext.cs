namespace OkrManagement.Core.Localization
{
    /// <summary>
    /// The language the current request asked for. Request-scoped: the API sets
    /// it once from Accept-Language and everything downstream reads it, so no
    /// layer has to pass a language through its own signatures.
    /// </summary>
    public interface ILanguageContext
    {
        string Language { get; }

        void Use(string? requested);
    }
}
