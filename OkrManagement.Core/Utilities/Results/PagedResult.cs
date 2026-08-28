namespace OkrManagement.Core.Utilities.Results
{
    /// <summary>
    /// One page of a larger result set, plus what a client needs to page through
    /// the rest. Used by listing endpoints that must not grow without bound.
    /// </summary>
    public class PagedResult<T>
    {
        /// <summary>Largest page a client may ask for, whatever it sends.</summary>
        public const int MaxPageSize = 100;

        public const int DefaultPageSize = 25;

        public List<T> Items { get; set; } = [];

        /// <summary>1-based.</summary>
        public int Page { get; set; }

        public int PageSize { get; set; }

        /// <summary>Rows matching the query, not rows on this page.</summary>
        public int TotalCount { get; set; }

        public int TotalPages => PageSize > 0 ? (int)Math.Ceiling(TotalCount / (double)PageSize) : 0;

        public bool HasPrevious => Page > 1;

        public bool HasNext => Page < TotalPages;

        /// <summary>
        /// Keeps a client from asking for page 0 or for the whole table. Every
        /// paged endpoint runs its inputs through this.
        /// </summary>
        public static (int Page, int PageSize) Normalize(int? page, int? pageSize) =>
            (Math.Max(page ?? 1, 1), Math.Clamp(pageSize ?? DefaultPageSize, 1, MaxPageSize));
    }
}
