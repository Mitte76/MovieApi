using MovieCore.DTOs.Create;
using MovieCore.DTOs.Query;
using MovieCore.DTOs.Read;
using MovieCore.DTOs.Update;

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
        /// <returns>The created movie.</returns>
        Task<MovieDto> CreateMovieAsync(MovieCreateDto dto);

        /// <summary>
        /// Updates an existing movie.
        /// </summary>
        /// <param name="id">The movie ID.</param>
        /// <param name="dto">The updated movie data.</param>
        /// <returns>True if the movie was updated; otherwise, false if it was not found.</returns>
        Task<bool> UpdateMovieAsync(int id, UpdateMovieDto dto);

        /// <summary>
        /// Deletes an existing movie.
        /// </summary>
        /// <param name="id">The movie ID.</param>
        /// <returns>True if the movie was deleted; otherwise, false if it was not found.</returns>
        Task<bool> DeleteMovieAsync(int id);
    }
}
