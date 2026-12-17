using MovieCore.DomainContracts;
using MovieCore.DTOs.Create;
using MovieCore.DTOs.Query;
using MovieCore.DTOs.Read;
using MovieCore.DTOs.Update;
using MovieCore.Models;
using MovieServiceContracts.Reviews;
using MovieServices.Mapping;
using MovieServiceContracts.Results;

namespace MovieServices.Reviews
{
    /// <summary>
    /// Implements review operations using the unit of work.
    /// </summary>
    /// <param name="unitOfWork">The unit of work used to access reviews and movies.</param>
    public class ReviewsService(IUnitOfWork unitOfWork) : IReviewService
    {
        private readonly IUnitOfWork _unitOfWork = unitOfWork;

        /// <summary>
        /// Creates a review for an existing movie.
        /// </summary>
        /// <param name="dto">The review data to create.</param>
        /// <returns>The created review, or a not-found error if its movie does not exist.</returns>
        public async Task<ServiceResult<ReviewDto>> CreateReviewAsync(ReviewCreateDto dto)
        {
            await using var transaction = await _unitOfWork.BeginMovieReviewTransactionAsync(dto.MovieId);
            var movie = await _unitOfWork.Movies.GetSingleAsync(dto.MovieId, new MovieIncludeOptions(), false);
            if (movie is null)
            {
                return ServiceResult<ReviewDto>.Failure(
                    new ServiceError(
                        ServiceErrorType.NotFound,
                        $"Ingen film hittades med id {dto.MovieId}."
                    )
                );
            }

            var limit = ReviewLimit.ForMovie(movie.ReleaseDate, ReviewLimit.Today(TimeProvider.System));
            if (await _unitOfWork.Reviews.CountForMovieAsync(dto.MovieId) >= limit)
            {
                return ServiceResult<ReviewDto>.Failure(new ServiceError(
                    ServiceErrorType.Validation,
                    $"A movie may have at most {limit} reviews.",
                    nameof(dto.MovieId)
                ));
            }

            Review review = new Review()
            {
                Rating = dto.Rating,
                ReviewerName = dto.ReviewerName,
                Comment = dto.Comment,
                MovieId = dto.MovieId,
            };

            _unitOfWork.Reviews.Add(review);
            await _unitOfWork.CompleteAsync();
            await transaction.CommitAsync();
            return ServiceResult<ReviewDto>.Success(DtoMapper.ReviewToDto(review));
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

        /// <inheritdoc />
        public async Task<IEnumerable<ReviewDto>?> GetMovieReviewsAsync(int movieId)
        {
            if (!await _unitOfWork.Movies.AnyAsync(movieId)) return null;
            var reviews = await _unitOfWork.Reviews.GetForMovieAsync(movieId);
            return reviews.Select(DtoMapper.ReviewToDto).ToList();
        }

        /// <inheritdoc />
        public async Task<PagedResult<ReviewDto>?> GetMovieReviewsPagedAsync(int movieId, PagingParameters paging)
        {
            if (!await _unitOfWork.Movies.AnyAsync(movieId)) return null;
            return MapPage(await _unitOfWork.Reviews.GetForMoviePagedAsync(movieId, paging));
        }

        /// <summary>
        /// Gets a page of reviews.
        /// </summary>
        /// <param name="paging">The requested page and page size.</param>
        /// <returns>The reviews and paging metadata.</returns>
        public async Task<PagedResult<ReviewDto>> GetReviewsPagedAsync(PagingParameters paging) =>
            MapPage(await _unitOfWork.Reviews.GetAllPagedAsync(paging));

        private static PagedResult<ReviewDto> MapPage(PagedResult<Review> paged)
        {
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
        /// <returns>Whether the update succeeded, or a not-found error if the review does not exist.</returns>
        public async Task<ServiceResult<bool>> UpdateReviewAsync(int id, ReviewUpdateDto dto)
        {
            Review? review = await _unitOfWork.Reviews.GetAsync(id, true);

            if (review == null)
            {
                return ServiceResult<bool>.Failure(
                    new ServiceError(ServiceErrorType.NotFound, "Review not found.")
                );
            }

            review.Rating = dto.Rating;
            review.ReviewerName = dto.ReviewerName;
            review.Comment = dto.Comment;
            await _unitOfWork.CompleteAsync();
            return ServiceResult<bool>.Success(true);
        }
    }
}
