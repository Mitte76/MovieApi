using Asp.Versioning;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.JsonPatch.SystemTextJson;
using Microsoft.AspNetCore.Mvc;
using MovieCore.DTOs.Create;
using MovieCore.DTOs.Query;
using MovieCore.DTOs.Read;
using MovieCore.DTOs.Update;
using MovieServiceContracts;
using MovieServiceContracts.Results;

namespace MovieApi.Controllers.v2
{
    /// <summary>Provides version 2 endpoints for managing movies and their actors.</summary>
    /// <param name="serviceManager">The service manager used for movie operations.</param>
    [ApiController]
    [ApiVersion("2.0")]
    [Route("api/v{version:apiVersion}/[controller]")]
    public class MoviesController(IServiceManager serviceManager) : ControllerBase
    {
        private readonly IServiceManager _serviceManager = serviceManager;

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
            return await _serviceManager.Movies.GetMoviesPagedAsync(filter, include, paging);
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
            var movie = await _serviceManager.Movies.GetMovieAsync(id, include);
            return movie is null
                ? Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Resource not found",
                    detail: "Movie not found."
                )
                : Ok(movie);
        }

        /// <summary>Gets a page of reviews belonging to a movie.</summary>
        /// <param name="movieId">The movie ID.</param>
        /// <param name="paging">The requested page and page size.</param>
        /// <returns>The reviews and paging metadata, or a not-found response.</returns>
        [HttpGet("{movieId:int}/reviews")]
        public async Task<ActionResult<PagedResult<ReviewDto>>> GetMovieReviews(int movieId, [FromQuery] PagingParameters paging)
        {
            var reviews = await _serviceManager.Reviews.GetMovieReviewsPagedAsync(movieId, paging);
            return reviews is null
                ? Problem(statusCode: StatusCodes.Status404NotFound, title: "Resource not found", detail: "Movie not found.")
                : Ok(reviews);
        }

        /// <summary>Creates a review for a movie, taking the movie ID from the route.</summary>
        /// <param name="movieId">The movie ID.</param>
        /// <param name="dto">The review rating, reviewer name, and comment.</param>
        /// <returns>The created review, or a not-found or validation response.</returns>
        [HttpPost("{movieId:int}/reviews")]
        public async Task<ActionResult<ReviewDto>> PostMovieReview(int movieId, MovieReviewCreateDto dto)
        {
            var result = await _serviceManager.Reviews.CreateReviewAsync(new ReviewCreateDto
            {
                MovieId = movieId,
                Rating = dto.Rating,
                ReviewerName = dto.ReviewerName,
                Comment = dto.Comment,
            });

            if (result.IsSuccess && result.Value is ReviewDto review)
            {
                return CreatedAtAction(
                    nameof(ReviewsController.GetReview),
                    "Reviews",
                    new { version = RouteData.Values["version"], id = review.Id },
                    review
                );
            }

            if (!result.IsSuccess && result.Error is { Type: ServiceErrorType.NotFound } notFoundError)
            {
                return Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Resource not found",
                    detail: notFoundError.Message
                );
            }

            if (!result.IsSuccess && result.Error is { Type: ServiceErrorType.Validation } validationError)
            {
                ModelState.AddModelError(validationError.PropertyName!, validationError.Message);
                return ValidationProblem(ModelState);
            }

            throw new InvalidOperationException("Unexpected result when creating a movie review.");
        }

        /// <summary>Gets a movie with its related data.</summary>
        /// <param name="id">The movie ID.</param>
        /// <returns>The movie, or a not-found response.</returns>
        [HttpGet("{id}/details")]
        public async Task<ActionResult<MovieDetailedDto>> GetMovieDetails(int id)
        {
            var movie = await _serviceManager.Movies.GetMovieDetailsAsync(id);
            return movie is null
                ? Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Resource not found",
                    detail: "Movie not found."
                )
                : Ok(movie);
        }

        /// <summary>Updates a movie and its supplied related data.</summary>
        /// <param name="id">The movie ID.</param>
        /// <param name="dtoMovie">The updated movie data.</param>
        /// <returns>No content, a not-found response, or a validation error.</returns>
        [HttpPut("{id}")]
        [ConcurrencyResource(ConcurrencyResource.Movie)]
        public async Task<IActionResult> PutMovie(int id, UpdateMovieDto dtoMovie)
        {
            var result = await _serviceManager.Movies.UpdateMovieAsync(id, dtoMovie);
            return MovieUpdateResult(result);
        }

        /// <summary>Partially updates a movie and its details.</summary>
        /// <param name="id">The movie ID.</param>
        /// <param name="patch">The JSON Patch operations.</param>
        /// <returns>No content, a not-found response, or a validation error.</returns>
        [HttpPatch("{id}")]
        [Consumes("application/json-patch+json")]
        [ConcurrencyResource(ConcurrencyResource.Movie)]
        public async Task<IActionResult> PatchMovie(int id, [FromBody] JsonPatchDocument<PatchMovieDto> patch)
        {
            return MovieUpdateResult(await _serviceManager.Movies.PatchMovieAsync(id, patch));
        }

        private IActionResult MovieUpdateResult(ServiceResult<bool> result)
        {
            if (result.IsSuccess && result.Value is true)
            {
                return NoContent();
            }

            if (!result.IsSuccess && result.Errors.All(error => error.Type == ServiceErrorType.NotFound))
            {
                return Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Resource not found",
                    detail: string.Join(" ", result.Errors.Select(error => error.Message))
                );
            }

            if (!result.IsSuccess && result.Errors.All(error => error.Type == ServiceErrorType.Validation))
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(error.PropertyName!, error.Message);
                }

                return ValidationProblem(ModelState);
            }

            throw new InvalidOperationException("Unexpected result when updating movie.");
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
            var result = await _serviceManager.Movies.UpdateMovieActorRoleAsync(
                movieId,
                actorId,
                dto.Role
            );

            if (result.IsSuccess && result.Value is true)
            {
                return NoContent();
            }

            if (!result.IsSuccess && result.Error is { Type: ServiceErrorType.NotFound } error)
            {
                return Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Resource not found",
                    detail: error.Message
                );
            }

            throw new InvalidOperationException("Unexpected result when updating movie actor role.");
        }

        private async Task<ActionResult<MovieActorDto>> AddMovieActorAsync(
            int movieId,
            int actorId,
            string? role
        )
        {
            var result = await _serviceManager.Movies.AddActorToMovieAsync(
                movieId,
                actorId,
                role
            );

            if (result.IsSuccess && result.Value is MovieActorDto movieActor)
            {
                return CreatedAtAction(nameof(GetMovie), new { id = movieId }, movieActor);
            }

            if (!result.IsSuccess && result.Error is { Type: ServiceErrorType.NotFound } notFoundError)
            {
                return Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Resource not found",
                    detail: notFoundError.Message
                );
            }

            if (!result.IsSuccess && result.Error is { Type: ServiceErrorType.Conflict } conflictError)
            {
                return Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    title: "Conflict",
                    detail: conflictError.Message
                );
            }

            if (!result.IsSuccess && result.Error is { Type: ServiceErrorType.Validation } validationError)
            {
                ModelState.AddModelError(validationError.PropertyName!, validationError.Message);
                return ValidationProblem(ModelState);
            }

            throw new InvalidOperationException("Unexpected result when linking actor to movie.");
        }

        /// <summary>Creates a movie.</summary>
        /// <param name="dtoMovie">The movie data and its related data.</param>
        /// <returns>The created movie, or a validation error.</returns>
        [HttpPost]
        public async Task<ActionResult<MovieDto>> PostMovie(MovieCreateDto dtoMovie)
        {
            var result = await _serviceManager.Movies.CreateMovieAsync(dtoMovie);

            if (result.IsSuccess && result.Value is MovieDto movie)
            {
                return CreatedAtAction(nameof(GetMovie), new { id = movie.Id }, movie);
            }

            if (!result.IsSuccess && result.Errors.All(error => error.Type == ServiceErrorType.Validation))
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(error.PropertyName!, error.Message);
                }

                return ValidationProblem(ModelState);
            }

            throw new InvalidOperationException("Unexpected result when creating movie.");
        }

        /// <summary>Deletes a movie by ID.</summary>
        /// <param name="id">The movie ID.</param>
        /// <returns>No content, or a not-found response.</returns>
        [HttpDelete("{id}")]
        [ConcurrencyResource(ConcurrencyResource.Movie)]
        public async Task<IActionResult> DeleteMovie(int id)
        {
            var deleted = await _serviceManager.Movies.DeleteMovieAsync(id);
            return deleted
                ? NoContent()
                : Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Resource not found",
                    detail: "Movie not found."
                );
        }
    }
}
