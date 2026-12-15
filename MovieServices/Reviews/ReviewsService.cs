using MovieCore.DomainContracts;
using MovieCore.DTOs.Create;
using MovieCore.DTOs.Query;
using MovieCore.DTOs.Read;
using MovieCore.DTOs.Update;
using MovieCore.Models;
using MovieServiceContracts.Reviews;
using MovieServices.Mapping;

namespace MovieServices.Reviews
{
    /// <summary>
    /// Implements review operations using the unit of work.
    /// </summary>
    /// <param name="unitOfWork">The unit of work used to access reviews.</param>
    public class ReviewsService(IUnitOfWork unitOfWork) : IReviewService
    {
        private readonly IUnitOfWork _unitOfWork = unitOfWork;

        /// <summary>
        /// Creates a review from the supplied data.
        /// </summary>
        /// <param name="dto">The review data to create.</param>
        /// <returns>The created review.</returns>
        public async Task<ReviewDto> CreateReviewAsync(ReviewCreateDto dto)
        {
            Review review = new Review()
            {
                Rating = dto.Rating,
                ReviewerName = dto.ReviewerName,
                Comment = dto.Comment,
                MovieId = dto.MovieId,
            };

            _unitOfWork.Reviews.Add(review);
            await _unitOfWork.CompleteAsync();
            return DtoMapper.ReviewToDto(review);
        }

        /// <summary>
        /// Deletes a review by ID.
        /// </summary>
        /// <param name="id">The review ID.</param>
        /// <returns>True if the review was deleted; otherwise, false if it was not found.</returns>
        public async Task<bool> DeleteReviewAsync(int id)
        {
            Review? review = await _unitOfWork.Reviews.GetAsync(id, true);

            if (review == null)
            {
                return false;
            }

            _unitOfWork.Reviews.Remove(review);
            await _unitOfWork.CompleteAsync();
            return true;
        }

        /// <summary>
        /// Gets a review by ID.
        /// </summary>
        /// <param name="id">The review ID.</param>
        /// <returns>The review, or null if it does not exist.</returns>
        public async Task<ReviewDto?> GetReviewAsync(int id)
        {
            Review? review = await _unitOfWork.Reviews.GetAsync(id, false);

            if (review == null)
            {
                return null;
            }

            return DtoMapper.ReviewToDto(review);
        }

        /// <summary>
        /// Gets all reviews.
        /// </summary>
        /// <returns>All reviews as DTOs.</returns>
        public async Task<IEnumerable<ReviewDto>> GetReviewsAsync()
        {
            IEnumerable<Review> reviews = await _unitOfWork.Reviews.GetAllAsync();

            return reviews.Select(review => DtoMapper.ReviewToDto(review)).ToList();
        }

        /// <summary>
        /// Gets a page of reviews.
        /// </summary>
        /// <param name="paging">The requested page and page size.</param>
        /// <returns>The reviews and paging metadata.</returns>
        public async Task<PagedResult<ReviewDto>> GetReviewsPagedAsync(PagingParameters paging)
        {
            PagedResult<Review> paged = await _unitOfWork.Reviews.GetAllPagedAsync(paging);

            return new PagedResult<ReviewDto>()
            {
                TotalItems = paged.TotalItems,
                CurrentPage = paged.CurrentPage,
                PageSize = paged.PageSize,
                TotalPages = paged.TotalPages,
                Items = paged.Items.Select(review => DtoMapper.ReviewToDto(review)).ToList(),
            };
        }

        /// <summary>
        /// Updates an existing review.
        /// </summary>
        /// <param name="id">The review ID.</param>
        /// <param name="dto">The updated review data.</param>
        /// <returns>True if the review was updated; otherwise, false if it was not found.</returns>
        public async Task<bool> UpdateReviewAsync(int id, ReviewUpdateDto dto)
        {
            Review? review = await _unitOfWork.Reviews.GetAsync(id, true);

            if (review == null)
            {
                return false;
            }

            review.MovieId = dto.MovieId;
            review.Rating = dto.Rating;
            review.ReviewerName = dto.ReviewerName;
            review.Comment = dto.Comment;
            await _unitOfWork.CompleteAsync();
            return true;
        }
    }
}
