using Asp.Versioning;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using MovieCore.DTOs.Create;
using MovieCore.DTOs.Query;
using MovieCore.DTOs.Read;
using MovieServiceContracts;
using MovieServiceContracts.Results;

namespace MovieApi.Controllers.v2
{
    /// <summary>
    /// Provides version 2 endpoints for managing genres.
    /// </summary>
    /// <param name="serviceManager">The service manager used to access genre services.</param>
    [ApiController]
    [ApiVersion("2.0")]
    [Route("api/v{version:apiVersion}/[controller]")]
    public class GenresController(IServiceManager serviceManager) : ControllerBase
    {
        private readonly IServiceManager _serviceManager = serviceManager;

        /// <summary>
        /// Gets a page of genres ordered by name.
        /// </summary>
        /// <param name="paging">The requested page and page size.</param>
        /// <returns>The requested genres and paging metadata.</returns>
        [HttpGet]
        public async Task<ActionResult<PagedResult<GenreDto>>> GetGenres(
            [FromQuery] PagingParameters paging
        )
        {
            return await _serviceManager.Genres.GetGenresPagedAsync(paging);
        }

        /// <summary>
        /// Gets a genre by ID.
        /// </summary>
        /// <param name="id">The genre ID.</param>
        /// <returns>The genre, or a not-found response.</returns>
        [HttpGet("{id:int}")]
        public async Task<ActionResult<GenreDto>> GetGenre(int id)
        {
            var genre = await _serviceManager.Genres.GetGenreAsync(id);

            if (genre is null)
            {
                return Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Resource not found",
                    detail: "Genre not found."
                );
            }

            return Ok(genre);
        }

        /// <summary>
        /// Creates a genre with a unique, non-empty name.
        /// </summary>
        /// <param name="dto">The genre data.</param>
        /// <returns>The created genre, or a validation error.</returns>
        [HttpPost]
        public async Task<ActionResult<GenreDto>> PostGenre(GenreCreateDto dto)
        {
            var result = await _serviceManager.Genres.CreateGenreAsync(dto);

            if (result.IsSuccess && result.Value is GenreDto)
            {
                return CreatedAtAction(
                    nameof(GetGenre),
                    new { id = result.Value.Id },
                    result.Value
                );
            }

            if (!result.IsSuccess && result.Error is { Type: ServiceErrorType.Validation } error)
            {
                ModelState.AddModelError(nameof(dto.GenreName), error.Message);
                return ValidationProblem(ModelState);
            }

            throw new InvalidOperationException("Unexpected result when creating genre.");
        }

        /// <summary>
        /// Updates a genre's name.
        /// </summary>
        /// <param name="id">The genre ID.</param>
        /// <param name="dto">The updated genre data.</param>
        /// <returns>No content, a not-found response, or a validation error.</returns>
        [HttpPut("{id:int}")]
        [ConcurrencyResource(ConcurrencyResource.Genre)]
        public async Task<IActionResult> PutGenre(int id, GenreCreateDto dto)
        {
            var result = await _serviceManager.Genres.UpdateGenreAsync(id, dto);

            if (result.IsSuccess && result.Value is true)
            {
                return NoContent();
            }

            if (!result.IsSuccess && result.Error is { Type: ServiceErrorType.NotFound } notFoundError)
            {
                return Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Resource not found",
                    detail: notFoundError.Message
                );
            }

            if (!result.IsSuccess && result.Error is { Type: ServiceErrorType.Validation } error)
            {
                ModelState.AddModelError(nameof(dto.GenreName), error.Message);
                return ValidationProblem(ModelState);
            }

            throw new InvalidOperationException("Unexpected result when updating genre.");
        }

        /// <summary>
        /// Deletes a genre by ID.
        /// </summary>
        /// <param name="id">The genre ID.</param>
        /// <returns>No content, or a not-found response.</returns>
        [HttpDelete("{id:int}")]
        [ConcurrencyResource(ConcurrencyResource.Genre)]
        public async Task<IActionResult> DeleteGenre(int id)
        {
            var result = await _serviceManager.Genres.DeleteGenreAsync(id);

            if (result.IsSuccess)
            {
                return NoContent();
            }

            if (result.Error is { Type: ServiceErrorType.NotFound } error)
            {
                return Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Resource not found",
                    detail: error.Message
                );
            }

            throw new InvalidOperationException("Unexpected error when deleting genre.");
        }
    }
}
