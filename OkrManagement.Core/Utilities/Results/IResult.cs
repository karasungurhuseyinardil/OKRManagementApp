namespace OkrManagement.Core.Utilities.Results
{
    public interface IResult
    {
        bool Success { get; }

        /// <summary>
        /// A message key, not a sentence: the API renders it in the language the
        /// request asked for. See MessageCatalog for what the keys say.
        /// </summary>
        string Message { get; }

        /// <summary>Fills the placeholders in the message, in order. Null when it has none.</summary>
        IReadOnlyList<object?>? MessageArgs { get; }
    }
}
