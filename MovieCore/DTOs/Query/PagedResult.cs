namespace MovieCore.DTOs.Query
{
    /// <summary>
    /// Contains a page of results and its paging metadata.
    /// </summary>
    /// <typeparam name="T">The type of items in the result.</typeparam>
    public class PagedResult<T>
    {
        /// <summary>
        /// Gets or sets the total number of items available.
        /// </summary>
        public int TotalItems { get; set; }

        /// <summary>
        /// Gets or sets the current page being used.
        /// </summary>
        public int CurrentPage { get; set; }

        /// <summary>
        /// Gets or sets the maximum number of items per page; the last page may contain fewer.
        /// </summary>
        public int PageSize { get; set; }

        /// <summary>
        /// Gets or sets the total number of pages available.
        /// </summary>
        public int TotalPages { get; set; }

        /// <summary>
        /// Gets or sets the items on the current page.
        /// </summary>
        public List<T> Items { get; set; } = [];
    }
}
