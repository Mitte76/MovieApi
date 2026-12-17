namespace MovieCore.DTOs.Query
{
    /// <summary>
    /// Defines the page number and page size for a paged result.
    /// </summary>
    public class PagingParameters
    {
        private const int MaxPageSize = 100;
        private int _pageSize = 10;
        private int _page = 1;

        /// <summary>
        /// Gets or sets the requested page number.
        /// </summary>
        public int Page
        {
            get => _page;
            set => _page = Math.Clamp(value, 1, int.MaxValue);
        }

        /// <summary>
        /// Gets or sets the number of items per page, limited to 100.
        /// </summary>
        public int PageSize
        {
            get => _pageSize;
            set => _pageSize = Math.Clamp(value, 1, MaxPageSize);
        }
    }
}
