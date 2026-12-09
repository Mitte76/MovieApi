using MovieCore.DTOs.Create;
using MovieCore.DTOs.Query;
using MovieCore.DTOs.Read;
using MovieCore.DTOs.Update;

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

        /// <summary>
        /// Gets a review by ID.
        /// </summary>
        /// <param name="id">The review ID.</param>
        /// <returns>The review, or null if it does not exist.</returns>
        Task<ReviewDto?> GetReviewAsync(int id);

        /// <summary>
        /// Creates a review from the supplied data.
        /// </summary>
        /// <param name="dto">The review data to create.</param>
        /// <returns>The created review.</returns>
        Task<ReviewDto> CreateReviewAsync(ReviewCreateDto dto);

        /// <summary>
        /// Updates an existing review.
        /// </summary>
        /// <param name="id">The review ID.</param>
        /// <param name="dto">The updated review data.</param>
        /// <returns>True if the review was updated; otherwise, false if it was not found.</returns>
        Task<bool> UpdateReviewAsync(int id, ReviewUpdateDto dto);

        /// <summary>
        /// Deletes an existing review.
        /// </summary>
        /// <param name="id">The review ID.</param>
        /// <returns>True if the review was deleted; otherwise, false if it was not found.</returns>
        Task<bool> DeleteReviewAsync(int id);
    }
}
