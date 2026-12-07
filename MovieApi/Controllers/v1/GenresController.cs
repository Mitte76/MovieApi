using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using MovieApi.Mapping;
using MovieCore.DomainContracts;
using MovieCore.DTOs.Create;
using MovieCore.DTOs.Read;
using MovieCore.Models;
using MovieData;

namespace MovieApi.Controllers.v1
{
    [ApiController]
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/[controller]")]
    public class GenresController(MovieApiContext context, IUnitOfWork unitOfWork) : ControllerBase
    {
        private readonly MovieApiContext _context = context;
        private readonly IUnitOfWork _unitOfWork = unitOfWork;

        [HttpGet]
        public async Task<ActionResult<IEnumerable<GenreDto>>> GetGenres()
        {
            var genres = await _unitOfWork.Genres.GetAllGenresAsync();
            return genres.Select(DtoMapper.GenreToDto).ToList();
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<GenreDto>> GetGenre(int id)
        {
            var genre = await _unitOfWork.Genres.GetSingleGenreAsync(id);

            if (genre is null)
            {
                return NotFound();
            }

            return DtoMapper.GenreToDto(genre);
        }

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

        [HttpPut("{id:int}")]
        public async Task<IActionResult> PutGenre(int id, GenreCreateDto dto)
        {
            var genre = await _unitOfWork.Genres.GetSingleGenreAsync(id);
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

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteGenre(int id)
        {
            var genre = await _context.Set<Genre>().FindAsync(id);
            if (genre is null)
            {
                return NotFound();
            }

            _context.Set<Genre>().Remove(genre);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
