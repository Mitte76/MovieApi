using Asp.Versioning;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using MovieCore.DTOs.Create;
using MovieCore.DTOs.Query;
using MovieCore.DTOs.Read;
using MovieCore.DTOs.Update;
using MovieServiceContracts;
using MovieServiceContracts.Results;

namespace MovieApi.Controllers.v2
{
    /// <summary>Provides version 2 endpoints for managing reviews.</summary>
    /// <param name="serviceManager">The service manager used to access review services.</param>
    [ApiController]
    [ApiVersion("2.0")]
    [Route("api/v{version:apiVersion}/[controller]")]
    public class ReviewsController(IServiceManager serviceManager) : ControllerBase
    {
        private readonly IServiceManager _serviceManager = serviceManager;

        /// <summary>Gets a page of reviews.</summary>
        /// <param name="paging">The requested page and page size.</param>
        /// <returns>The reviews and paging metadata.</returns>
        [HttpGet]
        public async Task<ActionResult<PagedResult<ReviewDto>>> GetReview(
            [FromQuery] PagingParameters paging
        )
        {
            return await _serviceManager.Reviews.GetReviewsPagedAsync(paging);
        }

        /// <summary>Gets a review by ID.</summary>
        /// <param name="id">The review ID.</param>
        /// <returns>The review, or a not-found response.</returns>
        [HttpGet("{id}")]
        public async Task<ActionResult<ReviewDto>> GetReview(int id)
        {
            var review = await _serviceManager.Reviews.GetReviewAsync(id);
            return review is null
                ? Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Resource not found",
                    detail: "Review not found."
                )
                : Ok(review);
        }

        /// <summary>Updates a review.</summary>
        /// <param name="id">The review ID.</param>
        /// <param name="dto">The updated review data.</param>
        /// <returns>No content, a not-found response, or a validation error.</returns>
        [HttpPut("{id}")]
        [ConcurrencyResource(ConcurrencyResource.Review)]
        public async Task<IActionResult> PutReview(int id, ReviewUpdateDto dto)
        {
            var result = await _serviceManager.Reviews.UpdateReviewAsync(id, dto);

            if (result.IsSuccess && result.Value is true)
            {
                return NoContent();
            }

            if (!result.IsSuccess && result.Error is { Type: ServiceErrorType.NotFound } error)
            {
                return Problem(statusCode: 404, title: "Resource not found", detail: error.Message);
            }

            throw new InvalidOperationException("Unexpected result when updating review.");
        }

        /// <summary>Creates a review for an existing movie.</summary>
        /// <param name="reviewDto">The review data, including its movie ID.</param>
        /// <returns>The created review, a not-found response, or a validation error.</returns>
        [HttpPost]
        public async Task<ActionResult<ReviewDto>> PostReview(ReviewCreateDto reviewDto)
        {
            var result = await _serviceManager.Reviews.CreateReviewAsync(reviewDto);

            if (result.IsSuccess && result.Value is ReviewDto review)
            {
                return CreatedAtAction(nameof(GetReview), new { id = review.Id }, review);
            }

            if (!result.IsSuccess && result.Error is { Type: ServiceErrorType.NotFound } error)
            {
                return Problem(statusCode: 404, title: "Resource not found", detail: error.Message);
            }

            if (!result.IsSuccess && result.Error is { Type: ServiceErrorType.Validation } validationError)
            {
                ModelState.AddModelError(validationError.PropertyName!, validationError.Message);
                return ValidationProblem(ModelState);
            }

            throw new InvalidOperationException("Unexpected result when creating review.");
        }

        /// <summary>Deletes a review by ID.</summary>
        /// <param name="id">The review ID.</param>
        /// <returns>No content, or a not-found response.</returns>
        [HttpDelete("{id}")]
        [ConcurrencyResource(ConcurrencyResource.Review)]
        public async Task<IActionResult> DeleteReview(int id)
        {
            var deleted = await _serviceManager.Reviews.DeleteReviewAsync(id);
            return deleted
                ? NoContent()
                : Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Resource not found",
                    detail: "Review not found."
                );
        }
    }
}
