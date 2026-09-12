namespace OkrManagement.Core.Localization
{
    /// <summary>
    /// The languages the application speaks. Everything a person reads - result
    /// messages, validation errors, notifications, audit summaries - is written
    /// in both, and the request says which one it wants.
    /// </summary>
    public static class AppLanguage
    {
        public const string Turkish = "tr";
        public const string English = "en";

        /// <summary>Used when a request says nothing, or asks for a language we do not speak.</summary>
        public const string Default = Turkish;

        public static readonly string[] All = [Turkish, English];

        /// <summary>
        /// Reduces anything a client might send - "TR", "en-GB", "tr-TR,tr;q=0.9"
        /// - to one of the supported codes.
        /// </summary>
        public static string Normalize(string? requested)
        {
            if (string.IsNullOrWhiteSpace(requested))
            {
                return Default;
            }

            // Accept-Language can carry a whole preference list; the first tag we
            // recognise wins, which is also how a browser means it to be read.
            foreach (var part in requested.Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                var tag = part.Split(';')[0].Trim();

                if (tag.Length == 0)
                {
                    continue;
                }

                var primary = tag.Split('-')[0];

                foreach (var supported in All)
                {
                    if (string.Equals(primary, supported, StringComparison.OrdinalIgnoreCase))
                    {
                        return supported;
                    }
                }
            }

            return Default;
        }
    }
}
