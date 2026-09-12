using System.Text.Json;

namespace OkrManagement.Core.Localization
{
    /// <summary>
    /// Carries the values inside a stored message - a title, a name, a date -
    /// so the sentence around them can be worded later, in whatever language
    /// the reader asked for.
    /// </summary>
    /// <remarks>
    /// Rows keep the arguments rather than the finished sentence: a
    /// notification filed in the night is read the next morning by someone who
    /// may have the interface in the other language.
    /// </remarks>
    public static class MessageArgs
    {
        private static readonly JsonSerializerOptions Options = new() { WriteIndented = false };

        public static string? Encode(IReadOnlyList<object?>? args) =>
            args is null || args.Count == 0
                ? null
                : JsonSerializer.Serialize(args, Options);

        /// <summary>
        /// Reads arguments back. A value that was written as a date comes back
        /// as one, so a message can still format it as a date.
        /// </summary>
        public static object?[]? Decode(string? encoded)
        {
            if (string.IsNullOrWhiteSpace(encoded))
            {
                return null;
            }

            try
            {
                using var document = JsonDocument.Parse(encoded);

                if (document.RootElement.ValueKind != JsonValueKind.Array)
                {
                    return null;
                }

                return [.. document.RootElement.EnumerateArray().Select(Read)];
            }
            catch (JsonException)
            {
                // A row written by something else, or damaged. The message is
                // still worth showing without its values.
                return null;
            }
        }

        private static object? Read(JsonElement element) => element.ValueKind switch
        {
            JsonValueKind.String => element.TryGetDateTime(out var date) ? date : element.GetString(),
            JsonValueKind.Number => element.TryGetInt64(out var whole) ? whole : element.GetDouble(),
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => null
        };
    }
}
