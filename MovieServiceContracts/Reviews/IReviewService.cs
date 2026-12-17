using MovieCore.DTOs.Create;
using MovieCore.DTOs.Query;
using MovieCore.DTOs.Read;
using MovieCore.DTOs.Update;
using MovieServiceContracts.Results;

namespace MovieServiceContracts.Reviews
{
    /// <summary>
    /// Defines operations for managing reviews.
    /// </summary>
    public interface IReviewService
    {
        /// <summary>
        /// Gets all reviews.
        /// </summary>
        /// <returns>The reviews.</returns>
        Task<IEnumerable<ReviewDto>> GetReviewsAsync();

        /// <summary>
        /// Gets a page of reviews.
        /// </summary>
        /// <param name="paging">The requested page and page size.</param>
        /// <returns>The reviews and paging metadata.</returns>
        Task<PagedResult<ReviewDto>> GetReviewsPagedAsync(PagingParameters paging);

        /// <summary>Gets a movie's reviews, or null if the movie does not exist.</summary>
        /// <param name="movieId">The movie ID.</param>
        /// <returns>The reviews, or null if the movie does not exist.</returns>
        Task<IEnumerable<ReviewDto>?> GetMovieReviewsAsync(int movieId);

        /// <summary>Gets a page of a movie's reviews, or null if the movie does not exist.</summary>
        /// <param name="movieId">The movie ID.</param>
        /// <param name="paging">The requested page and page size.</param>
        /// <returns>The reviews and paging metadata, or null if the movie does not exist.</returns>
        Task<PagedResult<ReviewDto>?> GetMovieReviewsPagedAsync(int movieId, PagingParameters paging);

        /// <summary>
        /// Gets a review by ID.
        /// </summary>
        /// <param name="id">The review ID.</param>
        /// <returns>The review, or null if it does not exist.</returns>
        Task<ReviewDto?> GetReviewAsync(int id);

        /// <summary>
        /// Creates a review for an existing movie.
        /// </summary>
        /// <param name="dto">The review data to create.</param>
        /// <returns>The created review, or a not-found error if its movie does not exist.</returns>
        Task<ServiceResult<ReviewDto>> CreateReviewAsync(ReviewCreateDto dto);

        /// <summary>
        /// Updates an existing review.
        /// </summary>
        /// <param name="id">The review ID.</param>
        /// <param name="dto">The updated review data.</param>
        /// <returns>
        /// Whether the update succeeded, or a not-found error if the review does not exist.
        /// </returns>
        Task<ServiceResult<bool>> UpdateReviewAsync(int id, ReviewUpdateDto dto);

        /// <summary>
        /// Deletes an existing review.
        /// </summary>
        /// <param name="id">The review ID.</param>
        /// <returns>True if the review was deleted; otherwise, false if it was not found.</returns>
        Task<bool> DeleteReviewAsync(int id);
    }
}
