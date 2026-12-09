using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MovieApi.Mapping;
using MovieCore.DomainContracts;
using MovieCore.DTOs.Create;
using MovieCore.DTOs.Query;
using MovieCore.DTOs.Read;
using MovieCore.DTOs.Update;
using MovieCore.Models;

namespace MovieApi.Controllers.v2
{
    [ApiController]
    [ApiVersion("2.0")]
    [Route("api/v{version:apiVersion}/[controller]")]
    public class ReviewsController(IUnitOfWork unitOfWork) : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork = unitOfWork;

        // GET: api/Review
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

        // GET: api/Review/5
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

        // PUT: api/Review/5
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

        // DELETE: api/Review/5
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
