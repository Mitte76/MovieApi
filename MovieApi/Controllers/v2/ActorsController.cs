using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MovieApi.Mapping;
using MovieCore.DTOs.Create;
using MovieCore.DTOs.Read;
using MovieCore.DTOs.Update;
using MovieCore.Models;
using MovieData;

namespace MovieApi.Controllers.v2
{
    [ApiController]
    [ApiVersion("2.0")]
    [Route("api/v{version:apiVersion}/[controller]")]
    public class ActorsController(MovieApiContext context) : ControllerBase
    {
        private readonly MovieApiContext _context = context;

        //GET: api/Actor
        [HttpGet]
        public async Task<ActionResult<IEnumerable<ActorDetailedDto>>> GetActor(
            [FromQuery] bool includeMovies = false
        )
        {
            IQueryable<Actor> query = _context.Actors.AsNoTracking();

            if (includeMovies)
            {
                query = query
                    .Include(actor => actor.MovieActors)
                        .ThenInclude(movieActor => movieActor.Movie)
                            .ThenInclude(movie => movie.Genres);
            }
            var actors = await query.ToListAsync();

            return actors
                .Select(actor => DtoMapper.ActorToDetailedDto(actor, includeMovies))
                .ToList();
        }

        // GET: api/Actor/5
        [HttpGet("{id}")]
        public async Task<ActionResult<ActorDto>> GetActor(int id)
        {
            var actor = await _context.Actors.FindAsync(id);

            if (actor == null)
            {
                return NotFound();
            }
            ActorDto actorDto = DtoMapper.ActorToDto(actor);

            return actorDto;
        }

        // PUT: api/Actor/5
        [HttpPut("{id}")]
        public async Task<IActionResult> PutActor(int id, ActorUpdateDto dto)
        {
            var actor = await _context.Actors.FindAsync(id);
            if (actor is null)
            {
                return NotFound();
            }

            actor.Name = dto.Name;
            actor.BirthYear = dto.BirthYear;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ActorExists(id))
                {
                    return NotFound();
                }

                throw;
            }

            return NoContent();
        }

        // POST: api/Actor
        [HttpPost]
        public async Task<ActionResult<ActorDto>> PostActor(ActorCreateDto dto)
        {
            var actor = new Actor { Name = dto.Name, BirthYear = dto.BirthYear };
            _context.Actors.Add(actor);
            await _context.SaveChangesAsync();

            var actorDto = DtoMapper.ActorToDto(actor);
            return CreatedAtAction(nameof(GetActor), new { id = actor.Id }, actorDto);
        }

        // DELETE: api/Actor/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteActor(int? id)
        {
            var actor = await _context.Actors.FindAsync(id);
            if (actor == null)
            {
                return NotFound();
            }

            _context.Actors.Remove(actor);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private bool ActorExists(int? id)
        {
            return _context.Actors.Any(e => e.Id == id);
        }
    }
}
