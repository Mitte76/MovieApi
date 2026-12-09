using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MovieServices.Mapping;
using MovieCore.DomainContracts;
using MovieCore.DTOs.Create;
using MovieCore.DTOs.Query;
using MovieCore.DTOs.Read;
using MovieCore.DTOs.Update;
using MovieCore.Models;

namespace MovieApi.Controllers.v2
{
    /// <summary>Provides version 2 endpoints for managing reviews.</summary>
    /// <param name="unitOfWork">The unit of work used to access reviews and movies.</param>
    [ApiController]
    [ApiVersion("2.0")]
    [Route("api/v{version:apiVersion}/[controller]")]
    public class ReviewsController(IUnitOfWork unitOfWork) : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork = unitOfWork;

        /// <summary>Gets a page of reviews.</summary>
        /// <param name="paging">The requested page and page size.</param>
        /// <returns>The reviews and paging metadata.</returns>
        [HttpGet]
        public async Task<ActionResult<PagedResult<ReviewDto>>> GetReview(
            [FromQuery] PagingParameters paging
        )
        {
            var reviews = await _unitOfWork.Reviews.GetAllPagedAsync(paging);

            return new PagedResult<ReviewDto>
            {
                TotalItems = reviews.TotalItems,
                CurrentPage = reviews.CurrentPage,
                PageSize = reviews.PageSize,
                TotalPages = reviews.TotalPages,
                Items = reviews.Items.Select(review => DtoMapper.ReviewToDto(review)).ToList(),
            };
        }

        /// <summary>Gets a review by ID.</summary>
        /// <param name="id">The review ID.</param>
        /// <returns>The review, or a not-found response.</returns>
        [HttpGet("{id}")]
        public async Task<ActionResult<ReviewDto>> GetReview(int id)
        {
            var review = await _unitOfWork.Reviews.GetAsync(id, false);

            if (review == null)
            {
                return NotFound();
            }

            ReviewDto reviewDto = DtoMapper.ReviewToDto(review);
            return reviewDto;
        }

        /// <summary>Updates a review.</summary>
        /// <param name="id">The review ID.</param>
        /// <param name="dto">The updated review data, including its movie ID.</param>
        /// <returns>No content, a not-found response, or a validation error.</returns>
        [HttpPut("{id}")]
        public async Task<IActionResult> PutReview(int id, ReviewUpdateDto dto)
        {
            var review = await _unitOfWork.Reviews.GetAsync(id, true);
            if (review is null)
            {
                return NotFound();
            }

            if (!await _unitOfWork.Movies.AnyAsync(dto.MovieId))
            {
                return NotFound($"Ingen film hittades med id {dto.MovieId}.");
            }

            review.MovieId = dto.MovieId;
            review.Rating = dto.Rating;
            review.ReviewerName = dto.ReviewerName;
            review.Comment = dto.Comment;

            try
            {
                await _unitOfWork.CompleteAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await ReviewExistsAsync(id))
                {
                    return NotFound();
                }

                throw;
            }

            return NoContent();
        }

        /// <summary>Creates a review for an existing movie.</summary>
        /// <param name="reviewDto">The review data, including its movie ID.</param>
        /// <returns>The created review, a not-found response, or a validation error.</returns>
        [HttpPost]
        public async Task<ActionResult<ReviewDto>> PostReview(ReviewCreateDto reviewDto)
        {
            if (!await _unitOfWork.Movies.AnyAsync(reviewDto.MovieId))
            {
                return NotFound($"Ingen film hittades med id {reviewDto.MovieId}.");
            }

            var review = new Review
            {
                MovieId = reviewDto.MovieId,
                Rating = reviewDto.Rating,
                ReviewerName = reviewDto.ReviewerName,
                Comment = reviewDto.Comment,
            };

            _unitOfWork.Reviews.Add(review);
            await _unitOfWork.CompleteAsync();

            return CreatedAtAction(
                "GetReview",
                new { id = review.Id },
                DtoMapper.ReviewToDto(review)
            );
        }

        /// <summary>Deletes a review by ID.</summary>
        /// <param name="id">The review ID.</param>
        /// <returns>No content, or a not-found response.</returns>
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteReview(int id)
        {
            var review = await _unitOfWork.Reviews.GetAsync(id, true);
            if (review == null)
            {
                return NotFound();
            }

            _unitOfWork.Reviews.Remove(review);
            await _unitOfWork.CompleteAsync();

            return NoContent();
        }

        private Task<bool> ReviewExistsAsync(int id)
        {
            return _unitOfWork.Reviews.AnyAsync(id);
        }
    }
}
