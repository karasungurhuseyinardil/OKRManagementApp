namespace OkrManagement.Core.Localization
{
    /// <summary>
    /// Turns a message key into the sentence a person reads. Keys travel through
    /// the application - in results, in validation errors, in stored rows - and
    /// are resolved as late as possible, because only the request knows which
    /// language it wants.
    /// </summary>
    public interface IMessageLocalizer
    {
        /// <summary>
        /// Renders <paramref name="key"/> in the requested language, or in the
        /// language of the current request when none is given. A key with no
        /// entry is returned as it came in, so a missing translation shows up as
        /// itself instead of an empty space.
        /// </summary>
        string Render(string? key, IReadOnlyList<object?>? args = null, string? language = null);
    }
}
