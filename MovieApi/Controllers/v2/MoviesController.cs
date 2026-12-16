using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using MovieServices.Mapping;
using MovieCore.DomainContracts;
using MovieCore.DTOs.Create;
using MovieCore.DTOs.Query;
using MovieCore.DTOs.Read;
using MovieCore.DTOs.Update;
using MovieCore.Models;

namespace MovieApi.Controllers.v2
{
    /// <summary>Provides version 2 endpoints for managing movies and their actors.</summary>
    /// <param name="unitOfWork">The unit of work used to access movie data.</param>
    [ApiController]
    [ApiVersion("2.0")]
    [Route("api/v{version:apiVersion}/[controller]")]
    public class MoviesController(IUnitOfWork unitOfWork) : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork = unitOfWork;

        /// <summary>Gets a page of movies matching the requested filters.</summary>
        /// <param name="include">Related data to include.</param>
        /// <param name="filter">Filters applied to the movies.</param>
        /// <param name="paging">The requested page and page size.</param>
        /// <returns>The matching movies and paging metadata.</returns>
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

        /// <summary>Gets a movie by ID.</summary>
        /// <param name="id">The movie ID.</param>
        /// <param name="include">Related data to include.</param>
        /// <returns>The movie, or a not-found response.</returns>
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

        /// <summary>Gets a movie with its related data.</summary>
        /// <param name="id">The movie ID.</param>
        /// <returns>The movie, or a not-found response.</returns>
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

        /// <summary>Updates a movie and its supplied related data.</summary>
        /// <param name="id">The movie ID.</param>
        /// <param name="dtoMovie">The updated movie data.</param>
        /// <returns>No content, a not-found response, or a validation error.</returns>
        [HttpPut("{id}")]
        [ConcurrencyResource(ConcurrencyResource.Movie)]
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

        /// <summary>Links an actor to a movie with an optional role.</summary>
        /// <param name="movieId">The movie ID.</param>
        /// <param name="dto">The actor ID and role.</param>
        /// <returns>The created association, a not-found response, a conflict, or a validation error.</returns>
        [HttpPost("{movieId:int}/actors")]
        public Task<ActionResult<MovieActorDto>> AddActorToMovie(
            int movieId,
            MovieActorCreateDto dto
        ) => AddMovieActorAsync(movieId, dto.ActorId, dto.Role);

        //TODO ta bort?
        /// <summary>Links an actor to a movie without a role.</summary>
        /// <param name="movieId">The movie ID.</param>
        /// <param name="actorId">The actor ID.</param>
        /// <returns>The created association, a not-found response, or a conflict.</returns>
        [HttpPost("{movieId:int}/actors/{actorId:int}")]
        public Task<ActionResult<MovieActorDto>> AddActorToMovie(int movieId, int actorId) =>
            AddMovieActorAsync(movieId, actorId, null);

        /// <summary>Updates the role of an actor linked to a movie.</summary>
        /// <param name="movieId">The movie ID.</param>
        /// <param name="actorId">The actor ID.</param>
        /// <param name="dto">The updated role.</param>
        /// <returns>No content, a not-found response, or a validation error.</returns>
        [HttpPut("{movieId:int}/actors/{actorId:int}")]
        [ConcurrencyResource(ConcurrencyResource.MovieActor)]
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

        /// <summary>Creates a movie.</summary>
        /// <param name="dtoMovie">The movie data and its related data.</param>
        /// <returns>The created movie, or a validation error.</returns>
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

        /// <summary>Deletes a movie by ID.</summary>
        /// <param name="id">The movie ID.</param>
        /// <returns>No content, or a not-found response.</returns>
        [HttpDelete("{id}")]
        [ConcurrencyResource(ConcurrencyResource.Movie)]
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
