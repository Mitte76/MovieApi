using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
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
    public class MoviesController(IUnitOfWork unitOfWork) : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork = unitOfWork;

        // GET: api/Movies?showAll=true
        // GET: api/Movies?showRoles=true&showReviews=true&genre=Crime&year=1992&actor=Harvey%20Keitel
        [HttpGet]
        public async Task<ActionResult<PagedResult<MovieDetailedDto>>> GetMovie(
            [FromQuery] MovieIncludeOptions include,
            [FromQuery] MovieFilter filter,
            [FromQuery] PagingParameters paging
        )
        {
            var includeDetails = include.ShowDetails || include.ShowAll;
            var includeReviews = include.ShowReviews || include.ShowAll;
            var includeActors = include.ShowActors || include.ShowAll;
            var includeRoles = include.ShowRoles || include.ShowAll;
            var includeGenre = include.ShowGenre || include.ShowAll;

            var movies = await _unitOfWork.Movies.GetAllFilteredPagedAsync(filter, include, paging);

            return new PagedResult<MovieDetailedDto>
            {
                TotalItems = movies.TotalItems,
                CurrentPage = movies.CurrentPage,
                PageSize = movies.PageSize,
                TotalPages = movies.TotalPages,
                Items = movies
                    .Items.Select(movie =>
                        DtoMapper.MovieToDetailedDto(
                            movie,
                            includeRoles,
                            includeActors,
                            includeDetails,
                            includeGenre,
                            includeReviews
                        )
                    )
                    .ToList(),
            };
        }

        // GET: api/Movies/5
        [HttpGet("{id}")]
        public async Task<ActionResult<MovieDetailedDto>> GetMovie(
            int id,
            [FromQuery] MovieIncludeOptions include
        )
        {
            var includeDetails = include.ShowDetails || include.ShowAll;
            var includeReviews = include.ShowReviews || include.ShowAll;
            var includeRoles = include.ShowRoles || include.ShowAll;
            var includeActors = include.ShowActors || include.ShowAll;
            var includeGenre = include.ShowGenre || include.ShowAll;

            var movie = await _unitOfWork.Movies.GetSingleAsync(id, include, false);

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
            var movie = await _unitOfWork.Movies.GetSingleAsync(
                id,
                new MovieIncludeOptions() { ShowAll = true },
                false
            );

            if (movie == null)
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
            var movie = await _unitOfWork.Movies.GetSingleForUpdateAsync(id);

            if (movie is null)
            {
                return NotFound();
            }

            var genreIds = dtoMovie.GenreIds.Distinct().ToArray();

            var genres = (await _unitOfWork.Genres.GetGenresForMovieAsync(genreIds)).ToList();

            if (genres.Count != genreIds.Length)
            {
                ModelState.AddModelError(
                    nameof(dtoMovie.GenreIds),
                    "One or more genre IDs do not exist."
                );
            }

            var actorIds = dtoMovie.ActorIds.Distinct().ToArray();

            var actors = (await _unitOfWork.Actors.GetActorsForMovieAsync(actorIds)).ToList();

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

            _unitOfWork.Movies.RemoveMovieActors(movieActorsToRemove);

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
                    _unitOfWork.Movies.RemoveDetails(movie.Details);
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

            await _unitOfWork.CompleteAsync();
            return NoContent();
        }

        [HttpPost("{movieId:int}/actors")]
        public Task<ActionResult<MovieActorDto>> AddActorToMovie(
            int movieId,
            MovieActorCreateDto dto
        ) => AddMovieActorAsync(movieId, dto.ActorId, dto.Role);

        //TODO ta bort?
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
            var movie = await _unitOfWork.Movies.GetSingleForUpdateAsync(movieId);
            if (movie is null)
            {
                return NotFound();
            }

            var movieActor = movie.MovieActors.FirstOrDefault(movieActor =>
                movieActor.ActorId == actorId
            );
            if (movieActor is null)
            {
                return NotFound();
            }

            movieActor.Role = dto.Role;
            await _unitOfWork.CompleteAsync();
            return NoContent();
        }

        private async Task<ActionResult<MovieActorDto>> AddMovieActorAsync(
            int movieId,
            int actorId,
            string? role
        )
        {
            var movie = await _unitOfWork.Movies.GetSingleForUpdateAsync(movieId);
            if (movie is null)
            {
                return NotFound($"Movie {movieId} was not found.");
            }

            var actor = await _unitOfWork.Actors.GetActorAsync(actorId, true);

            if (actor is null)
            {
                return NotFound($"Actor {actorId} was not found.");
            }

            if (movie.MovieActors.Any(movieActor => movieActor.ActorId == actorId))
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

            movie.MovieActors.Add(movieActor);
            await _unitOfWork.CompleteAsync();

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
            var genres = (await _unitOfWork.Genres.GetGenresForMovieAsync(genreIds)).ToList();

            if (genres.Count != genreIds.Length)
            {
                ModelState.AddModelError(
                    nameof(dtoMovie.GenreIds),
                    "One or more genre IDs do not exist."
                );
            }

            var actorIds = dtoMovie.ActorIds.Distinct().ToArray();
            var actors = (await _unitOfWork.Actors.GetActorsForMovieAsync(actorIds)).ToList();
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

            _unitOfWork.Movies.Add(movie);
            await _unitOfWork.CompleteAsync();

            return CreatedAtAction(
                nameof(GetMovie),
                new { id = movie.Id },
                DtoMapper.MovieToDto(movie)
            );
        }

        // DELETE: api/Movies/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteMovie(int id)
        {
            var movie = await _unitOfWork.Movies.GetSingleAsync(
                id,
                new MovieIncludeOptions(),
                true
            );
            if (movie == null)
            {
                return NotFound();
            }

            _unitOfWork.Movies.Remove(movie);
            await _unitOfWork.CompleteAsync();

            return NoContent();
        }
    }
}
