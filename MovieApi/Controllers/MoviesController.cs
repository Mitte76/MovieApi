using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MovieApi.Data;
using MovieApi.DTOs.Create;
using MovieApi.DTOs.Read;
using MovieApi.DTOs.Update;
using MovieApi.Mapping;
using MovieApi.Models;

namespace MovieApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class MoviesController(MovieApiContext context) : ControllerBase
    {
        private readonly MovieApiContext _context = context;

        // GET: api/Movies?showAll=true
        // GET: api/Movies?showRoles=true&showReviews=true&genre=Crime&year=1992&actor=Harvey%20Keitel
        [HttpGet]
        public async Task<ActionResult<IEnumerable<MovieDetailedDto>>> GetMovie(
            [FromQuery] bool showDetails = false,
            [FromQuery] bool showReviews = false,
            [FromQuery] bool showActors = false,
            [FromQuery] bool showRoles = false,
            [FromQuery] bool showGenre = false,
            [FromQuery] bool showAll = false,
            [FromQuery] string? genre = null,
            [FromQuery] string? year = null,
            [FromQuery] string? actor = null
        )
        {
            var includeDetails = showDetails || showAll;
            var includeReviews = showReviews || showAll;
            var includeActors = showActors || showAll;
            var includeRoles = showRoles || showAll;
            var includeGenre = showGenre || showAll;

            IQueryable<Movie> query = _context.Movies.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(genre))
            {
                var genreFilter = genre.Trim();
                query = query.Where(movie =>
                    movie.Genres.Any(movieGenre => movieGenre.GenreName == genreFilter)
                );
            }

            if (!string.IsNullOrWhiteSpace(actor))
            {
                var actorFilter = actor.Trim();
                query = query.Where(movie =>
                    movie.MovieActors.Any(movieActor => movieActor.Actor.Name == actorFilter)
                );
            }

            if (!string.IsNullOrWhiteSpace(year))
            {
                var yearFilter = year.Trim();
                query = query.Where(movie => movie.Year == yearFilter);
            }

            if (includeDetails)
            {
                query = query.Include(movie => movie.Details);
            }

            if (includeReviews)
            {
                query = query.Include(movie => movie.Reviews);
            }

            if (includeRoles || includeActors)
            {
                query = query
                    .Include(movie => movie.MovieActors)
                        .ThenInclude(movieActor => movieActor.Actor);
            }

            if (includeGenre)
            {
                query = query.Include(movie => movie.Genres);
            }

            var movies = await query.ToListAsync();

            return movies
                .Select(movie =>
                    DtoMapper.MovieToDetailedDto(
                        movie,
                        includeRoles,
                        includeActors,
                        includeDetails,
                        includeGenre,
                        includeReviews
                    )
                )
                .ToList();
        }

        // GET: api/Movies/5
        [HttpGet("{id}")]
        public async Task<ActionResult<MovieDetailedDto>> GetMovie(
            int id,
            [FromQuery] bool showDetails = false,
            [FromQuery] bool showReviews = false,
            [FromQuery] bool showActors = false,
            [FromQuery] bool showRoles = false,
            [FromQuery] bool showGenre = false,
            [FromQuery] bool showAll = false
        )
        {
            var includeDetails = showDetails || showAll;
            var includeReviews = showReviews || showAll;
            var includeRoles = showRoles || showAll;
            var includeActors = showActors || showAll;
            var includeGenre = showGenre || showAll;

            IQueryable<Movie> query = _context.Movies.AsNoTracking();

            if (includeDetails)
            {
                query = query.Include(movie => movie.Details);
            }

            if (includeReviews)
            {
                query = query.Include(movie => movie.Reviews);
            }

            if (includeRoles || includeActors)
            {
                query = query
                    .Include(movie => movie.MovieActors)
                        .ThenInclude(movieActor => movieActor.Actor);
            }

            if (includeGenre)
            {
                query = query.Include(movie => movie.Genres);
            }

            var movie = await query.FirstOrDefaultAsync(movie => movie.Id == id);

            if (movie == null)
            {
                return NotFound();
            }

            MovieDetailedDto movieDetailedDto = DtoMapper.MovieToDetailedDto(
                movie,
                includeRoles,
                includeActors,
                includeDetails,
                includeGenre,
                includeReviews
            );

            return movieDetailedDto;
        }

        // GET: api/Movies/5/details
        [HttpGet("{id}/details")]
        public async Task<ActionResult<MovieDetailedDto>> GetMovieDetails(int id)
        {
            var movie = await _context
                .Movies.AsNoTracking()
                .Include(movie => movie.Details)
                .Include(movie => movie.Reviews)
                .Include(movie => movie.MovieActors)
                    .ThenInclude(movieActor => movieActor.Actor)
                .Include(movie => movie.Genres)
                .FirstOrDefaultAsync(movie => movie.Id == id);

            if (movie == null || movie.Details == null)
            {
                return NotFound();
            }
            MovieDetailedDto movieDetailedDto = DtoMapper.MovieToDetailedDto(movie);

            return movieDetailedDto;
        }

        // PUT: api/Movies/5
        [HttpPut("{id}")]
        public async Task<IActionResult> PutMovie(int id, UpdateMovieDto dtoMovie)
        {
            var movie = await _context
                .Movies.Include(movie => movie.Genres)
                .Include(movie => movie.MovieActors)
                    .ThenInclude(movieActor => movieActor.Actor)
                .Include(movie => movie.Details)
                .FirstOrDefaultAsync(movie => movie.Id == id);

            if (movie is null)
            {
                return NotFound();
            }

            var genreIds = dtoMovie.GenreIds.Distinct().ToArray();
            var genres = await _context
                .Set<Genre>()
                .Where(genre => genreIds.Contains(genre.Id))
                .ToListAsync();

            if (genres.Count != genreIds.Length)
            {
                ModelState.AddModelError(
                    nameof(dtoMovie.GenreIds),
                    "One or more genre IDs do not exist."
                );
            }

            var actorIds = dtoMovie.ActorIds.Distinct().ToArray();
            var actors = await _context
                .Set<Actor>()
                .Where(actor => actorIds.Contains(actor.Id))
                .ToListAsync();

            if (actors.Count != actorIds.Length)
            {
                ModelState.AddModelError(
                    nameof(dtoMovie.ActorIds),
                    "One or more actor IDs do not exist."
                );
            }

            if (!ModelState.IsValid)
            {
                return ValidationProblem(ModelState);
            }

            movie.Title = dtoMovie.Title;
            movie.Year = dtoMovie.Year;
            movie.Duration = dtoMovie.Duration;
            movie.Genres = genres;

            var movieActorsToRemove = movie
                .MovieActors.Where(movieActor => !actorIds.Contains(movieActor.ActorId))
                .ToList();

            _context.MovieActors.RemoveRange(movieActorsToRemove);

            foreach (var actorId in actorIds)
            {
                if (!movie.MovieActors.Any(movieActor => movieActor.ActorId == actorId))
                {
                    movie.MovieActors.Add(new MovieActor { ActorId = actorId });
                }
            }
            if (dtoMovie.Details is null)
            {
                if (movie.Details is not null)
                {
                    _context.Remove(movie.Details);
                    movie.Details = null;
                }
            }
            else if (movie.Details is null)
            {
                movie.Details = new MovieDetails
                {
                    Budget = dtoMovie.Details.Budget,
                    Synopsis = dtoMovie.Details.Synopsis,
                    Language = dtoMovie.Details.Language,
                };
            }
            else
            {
                movie.Details.Budget = dtoMovie.Details.Budget;
                movie.Details.Synopsis = dtoMovie.Details.Synopsis;
                movie.Details.Language = dtoMovie.Details.Language;
            }

            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpPost("{movieId:int}/actors")]
        public Task<ActionResult<MovieActorDto>> AddActorToMovie(
            int movieId,
            MovieActorCreateDto dto
        ) => AddMovieActorAsync(movieId, dto.ActorId, dto.Role);

        [HttpPost("{movieId:int}/actors/{actorId:int}")]
        public Task<ActionResult<MovieActorDto>> AddActorToMovie(int movieId, int actorId) =>
            AddMovieActorAsync(movieId, actorId, null);

        [HttpPut("{movieId:int}/actors/{actorId:int}")]
        public async Task<IActionResult> UpdateMovieActorRole(
            int movieId,
            int actorId,
            MovieActorUpdateDto dto
        )
        {
            var movieActor = await _context.MovieActors.FindAsync(movieId, actorId);
            if (movieActor is null)
            {
                return NotFound();
            }

            movieActor.Role = dto.Role;
            await _context.SaveChangesAsync();
            return NoContent();
        }

        private async Task<ActionResult<MovieActorDto>> AddMovieActorAsync(
            int movieId,
            int actorId,
            string? role
        )
        {
            var movie = await _context.Movies.FindAsync(movieId);
            if (movie is null)
            {
                return NotFound($"Movie {movieId} was not found.");
            }

            var actor = await _context.Actors.FindAsync(actorId);
            if (actor is null)
            {
                return NotFound($"Actor {actorId} was not found.");
            }

            var existingLink = await _context.MovieActors.AnyAsync(movieActor =>
                movieActor.MovieId == movieId && movieActor.ActorId == actorId
            );
            if (existingLink)
            {
                return Conflict("This actor is already linked to the movie.");
            }

            var movieActor = new MovieActor
            {
                MovieId = movieId,
                ActorId = actor.Id,
                Role = role,
                Actor = actor,
            };

            _context.MovieActors.Add(movieActor);
            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetMovie),
                new { id = movieId },
                DtoMapper.MovieActorToDto(movieActor)
            );
        }

        // POST: api/Movies
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPost]
        public async Task<ActionResult<MovieDto>> PostMovie(MovieCreateDto dtoMovie)
        {
            var genreIds = dtoMovie.GenreIds.Distinct().ToArray();
            var genres = await _context
                .Set<Genre>()
                .Where(genre => genreIds.Contains(genre.Id))
                .ToListAsync();

            if (genres.Count != genreIds.Length)
            {
                ModelState.AddModelError(
                    nameof(dtoMovie.GenreIds),
                    "One or more genre IDs do not exist."
                );
            }

            var actorIds = dtoMovie.ActorIds.Distinct().ToArray();
            var actors = await _context
                .Set<Actor>()
                .Where(actor => actorIds.Contains(actor.Id))
                .ToListAsync();

            if (actors.Count != actorIds.Length)
            {
                ModelState.AddModelError(
                    nameof(dtoMovie.ActorIds),
                    "One or more actor IDs do not exist."
                );
            }

            if (!ModelState.IsValid)
            {
                return ValidationProblem(ModelState);
            }

            var movie = new Movie
            {
                Year = dtoMovie.Year,
                Duration = dtoMovie.Duration,
                Title = dtoMovie.Title,
                Genres = genres,
                MovieActors = actors
                    .Select(actor => new MovieActor { ActorId = actor.Id })
                    .ToList(),
                Reviews = dtoMovie
                    .Reviews.Select(review => new Review
                    {
                        Rating = review.Rating,
                        ReviewerName = review.ReviewerName,
                        Comment = review.Comment,
                    })
                    .ToList(),
                Details = dtoMovie.Details is null
                    ? null
                    : new MovieDetails
                    {
                        Budget = dtoMovie.Details.Budget,
                        Synopsis = dtoMovie.Details.Synopsis,
                        Language = dtoMovie.Details.Language,
                    },
            };

            _context.Movies.Add(movie);
            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetMovie),
                new { id = movie.Id },
                DtoMapper.MovieToDto(movie)
            );
        }

        // DELETE: api/Movies/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteMovie(int? id)
        {
            var movie = await _context.Movies.FindAsync(id);
            if (movie == null)
            {
                return NotFound();
            }

            _context.Movies.Remove(movie);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
