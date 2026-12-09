using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using MovieServices.Mapping;
using MovieCore.DomainContracts;
using MovieCore.DTOs.Create;
using MovieCore.DTOs.Read;
using MovieCore.Models;

namespace MovieApi.Controllers.v1
{
    /// <summary>
    /// Provides version 1 endpoints for managing genres.
    /// </summary>
    /// <param name="unitOfWork">The unit of work used to access genres.</param>
    [ApiController]
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/[controller]")]
    public class GenresController(IUnitOfWork unitOfWork) : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork = unitOfWork;

        /// <summary>
        /// Gets all genres ordered by name.
        /// </summary>
        /// <returns>The list of genres.</returns>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<GenreDto>>> GetGenres()
        {
            var genres = await _unitOfWork.Genres.GetAllGenresAsync();
            return genres.Select(DtoMapper.GenreToDto).ToList();
        }

        /// <summary>
        /// Gets a genre by ID.
        /// </summary>
        /// <param name="id">The genre ID.</param>
        /// <returns>The genre, or a not-found response.</returns>
        [HttpGet("{id:int}")]
        public async Task<ActionResult<GenreDto>> GetGenre(int id)
        {
            var genre = await _unitOfWork.Genres.GetSingleGenreAsync(id, false);

            if (genre is null)
            {
                return NotFound();
            }

            return DtoMapper.GenreToDto(genre);
        }

        /// <summary>
        /// Creates a genre with a unique, non-empty name.
        /// </summary>
        /// <param name="dto">The genre data.</param>
        /// <returns>The created genre, or a validation error.</returns>
        [HttpPost]
        public async Task<ActionResult<GenreDto>> PostGenre(GenreCreateDto dto)
        {
            var genreName = dto.GenreName.Trim();
            if (string.IsNullOrWhiteSpace(genreName))
            {
                ModelState.AddModelError(nameof(dto.GenreName), "Genre name cannot be empty.");
                return ValidationProblem(ModelState);
            }

            if (await _unitOfWork.Genres.AnyWithNameAsync(genreName))
            {
                ModelState.AddModelError(
                    nameof(dto.GenreName),
                    "A genre with this name already exists."
                );
                return ValidationProblem(ModelState);
            }

            var genre = new Genre { GenreName = genreName };

            _unitOfWork.Genres.Add(genre);
            await _unitOfWork.CompleteAsync();

            var genreDto = DtoMapper.GenreToDto(genre);
            return CreatedAtAction(nameof(GetGenre), new { id = genre.Id }, genreDto);
        }

        /// <summary>
        /// Updates a genre's name.
        /// </summary>
        /// <param name="id">The genre ID.</param>
        /// <param name="dto">The updated genre data.</param>
        /// <returns>No content, a not-found response, or a validation error.</returns>
        [HttpPut("{id:int}")]
        public async Task<IActionResult> PutGenre(int id, GenreCreateDto dto)
        {
            var genre = await _unitOfWork.Genres.GetSingleGenreAsync(id, true);
            if (genre is null)
            {
                return NotFound();
            }

            var genreName = dto.GenreName.Trim();
            if (string.IsNullOrWhiteSpace(genreName))
            {
                ModelState.AddModelError(nameof(dto.GenreName), "Genre name cannot be empty.");
                return ValidationProblem(ModelState);
            }

            if (await _unitOfWork.Genres.AnyWithNameAsync(genreName, id))
            {
                ModelState.AddModelError(
                    nameof(dto.GenreName),
                    "A genre with this name already exists."
                );
                return ValidationProblem(ModelState);
            }

            genre.GenreName = genreName;

            await _unitOfWork.CompleteAsync();

            return NoContent();
        }

        /// <summary>
        /// Deletes a genre by ID.
        /// </summary>
        /// <param name="id">The genre ID.</param>
        /// <returns>No content, or a not-found response.</returns>
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteGenre(int id)
        {
            var genre = await _unitOfWork.Genres.GetSingleGenreAsync(id, true);

            if (genre is null)
            {
                return NotFound();
            }

            _unitOfWork.Genres.Remove(genre);
            await _unitOfWork.CompleteAsync();

            return NoContent();
        }
    }
}
