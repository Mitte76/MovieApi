using Microsoft.AspNetCore.JsonPatch.SystemTextJson;
using MovieCore.DTOs.Create;
using MovieCore.DTOs.Query;
using MovieCore.DTOs.Read;
using MovieCore.DTOs.Update;
using MovieServiceContracts.Results;

namespace MovieServiceContracts.Movies
{
    /// <summary>
    /// Defines operations for managing movies.
    /// </summary>
    public interface IMovieService
    {
        /// <summary>
        /// Gets movies matching the specified filters and include options.
        /// </summary>
        /// <param name="filter">Filters to apply to the movies.</param>
        /// <param name="include">Related data to include.</param>
        /// <returns>The matching movies as detailed DTOs.</returns>
        Task<IEnumerable<MovieDetailedDto>> GetMoviesAsync(
            MovieFilter filter,
            MovieIncludeOptions include
        );

        /// <summary>
        /// Gets a page of movies matching the specified filters and include options.
        /// </summary>
        /// <param name="filter">Filters to apply to the movies.</param>
        /// <param name="include">Related data to include.</param>
        /// <param name="paging">The requested page and page size.</param>
        /// <returns>The matching movies and paging metadata.</returns>
        Task<PagedResult<MovieDetailedDto>> GetMoviesPagedAsync(
            MovieFilter filter,
            MovieIncludeOptions include,
            PagingParameters paging
        );

        /// <summary>
        /// Gets a movie by ID with the requested related data.
        /// </summary>
        /// <param name="id">The movie ID.</param>
        /// <param name="include">Related data to include.</param>
        /// <returns>The movie, or null if it does not exist.</returns>
        Task<MovieDetailedDto?> GetMovieAsync(int id, MovieIncludeOptions include);

        /// <summary>
        /// Gets a movie by ID with all details and related data.
        /// </summary>
        /// <param name="id">The movie ID.</param>
        /// <returns>The movie, or null if it does not exist.</returns>
        Task<MovieDetailedDto?> GetMovieDetailsAsync(int id);

        /// <summary>
        /// Creates a movie from the supplied data.
        /// </summary>
        /// <param name="dto">The movie data to create.</param>
        /// <returns>The created movie, or validation errors for related IDs that do not exist.</returns>
        Task<ServiceResult<MovieDto>> CreateMovieAsync(MovieCreateDto dto);

        /// <summary>
        /// Updates an existing movie and its supplied related data.
        /// </summary>
        /// <param name="id">The movie ID.</param>
        /// <param name="dto">The updated movie data.</param>
        /// <returns>Success, not found, or validation errors for related IDs that do not exist.</returns>
        Task<ServiceResult<bool>> UpdateMovieAsync(int id, UpdateMovieDto dto);

        /// <summary>Applies a partial update to a movie and its details.</summary>
        /// <param name="id">The movie ID.</param>
        /// <param name="patch">The JSON Patch operations.</param>
        /// <returns>Success, not found, or validation errors.</returns>
        Task<ServiceResult<bool>> PatchMovieAsync(int id, JsonPatchDocument<PatchMovieDto> patch);

        /// <summary>
        /// Links an actor to a movie.
        /// </summary>
        /// <param name="movieId">The movie ID.</param>
        /// <param name="actorId">The actor ID.</param>
        /// <param name="role">The actor's role in the movie.</param>
        /// <returns>The association, or not-found/conflict errors.</returns>
        Task<ServiceResult<MovieActorDto>> AddActorToMovieAsync(
            int movieId,
            int actorId,
            string? role
        );

        /// <summary>
        /// Updates the role for an actor linked to a movie.
        /// </summary>
        /// <param name="movieId">The movie ID.</param>
        /// <param name="actorId">The actor ID.</param>
        /// <param name="role">The updated role.</param>
        /// <returns>Success, or a not-found error if the movie or association does not exist.</returns>
        Task<ServiceResult<bool>> UpdateMovieActorRoleAsync(int movieId, int actorId, string role);

        /// <summary>
        /// Deletes an existing movie.
        /// </summary>
        /// <param name="id">The movie ID.</param>
        /// <returns>True if the movie was deleted; otherwise, false if it was not found.</returns>
        Task<bool> DeleteMovieAsync(int id);
    }
}
