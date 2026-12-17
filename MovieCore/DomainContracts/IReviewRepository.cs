using MovieCore.DTOs.Query;
using MovieCore.Models;

namespace MovieCore.DomainContracts
{
    /// <summary>
    /// Provides access to reviews.
    /// </summary>
    public interface IReviewRepository
    {
        /// <summary>
        /// Gets all reviews without pagination.
        /// </summary>
        /// <returns>All reviews.</returns>
        Task<IEnumerable<Review>> GetAllAsync();

        /// <summary>
        /// Gets a page of reviews and its paging metadata.
        /// </summary>
        /// <param name="paging">The requested page and page size.</param>
        /// <returns>The requested page of reviews and its metadata.</returns>
        Task<PagedResult<Review>> GetAllPagedAsync(PagingParameters paging);

        /// <summary>Gets reviews belonging to one movie, ordered by ID.</summary>
        Task<IEnumerable<Review>> GetForMovieAsync(int movieId);

        /// <summary>Gets a page of reviews belonging to one movie.</summary>
        Task<PagedResult<Review>> GetForMoviePagedAsync(int movieId, PagingParameters paging);

        Task<int> CountForMovieAsync(int movieId);
        Task<IReadOnlyList<int>> GetMovieIdsWithMoreThanAsync(int count);
        Task<IReadOnlyList<Review>> GetExcessForMovieAsync(int movieId, int limit);

        /// <summary>
        /// Gets a review by ID.
        /// </summary>
        /// <param name="id">The review ID.</param>
        /// <param name="trackChanges">Whether to track changes to the review.</param>
        /// <returns>The matching review, or null if it does not exist.</returns>
        Task<Review?> GetAsync(int id, bool trackChanges);

        /// <summary>
        /// Checks whether a review exists.
        /// </summary>
        /// <param name="id">The review ID.</param>
        /// <returns>True if the review exists; otherwise, false.</returns>
        Task<bool> AnyAsync(int id);

        /// <summary>
        /// Adds a review to the repository.
        /// </summary>
        /// <param name="review">The review to add.</param>
        void Add(Review review);

        /// <summary>
        /// Marks a review as updated.
        /// </summary>
        /// <param name="review">The review to update.</param>
        void Update(Review review);

        /// <summary>
        /// Removes a review from the repository.
        /// </summary>
        /// <param name="review">The review to remove.</param>
        void Remove(Review review);
    }
}
