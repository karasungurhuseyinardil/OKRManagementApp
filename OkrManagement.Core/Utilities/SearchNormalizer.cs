using System.Text;

namespace OkrManagement.Core.Utilities
{
    /// <summary>
    /// Folds text into the form searches are matched on: lower case, with
    /// Turkish letters reduced to their ASCII shape.
    /// </summary>
    /// <remarks>
    /// SQLite compares LIKE case-insensitively for ASCII only, so "İlker" and
    /// "ilker" never matched each other. Storing a folded copy alongside the
    /// original and folding the search term the same way makes them equal, and
    /// also lets someone typing on an English keyboard find "Şule" as "sule".
    /// </remarks>
    public static class SearchNormalizer
    {
        public static string Normalize(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            var builder = new StringBuilder(value.Length);

            foreach (var character in value.Trim())
            {
                builder.Append(Fold(character));
            }

            return builder.ToString();
        }

        /// <summary>Joins several fields into one searchable value.</summary>
        public static string Combine(params string?[] values) =>
            Normalize(string.Join(' ', values.Where(v => !string.IsNullOrWhiteSpace(v))));

        private static char Fold(char character) => character switch
        {
            // Both dotted and dotless i collapse to the same letter: a search is
            // not the place to insist on the difference.
            'İ' or 'I' or 'ı' or 'i' => 'i',
            'Ş' or 'ş' => 's',
            'Ğ' or 'ğ' => 'g',
            'Ü' or 'ü' => 'u',
            'Ö' or 'ö' => 'o',
            'Ç' or 'ç' => 'c',
            _ => char.ToLowerInvariant(character)
        };
    }
}
