using MovieCore.DTOs.Query;
using MovieCore.Models;

namespace MovieCore.DomainContracts
{
    /// <summary>
    /// Provides access to movies and their related data.
    /// </summary>
    public interface IMovieRepository
    {
        /// <summary>
        /// Gets all movies matching the filters without pagination.
        /// </summary>
        /// <param name="filter">Filters applied to the movies.</param>
        /// <param name="include">Related data to include.</param>
        /// <returns>The matching movies.</returns>
        Task<IEnumerable<Movie>> GetAllFilteredAsync(
            MovieFilter filter,
            MovieIncludeOptions include
        );

        /// <summary>
        /// Gets a filtered page of movies and its paging metadata.
        /// </summary>
        /// <param name="filter">Filters applied to the movies.</param>
        /// <param name="include">Related data to include.</param>
        /// <param name="paging">The requested page and page size.</param>
        /// <returns>The requested page of movies and its metadata.</returns>
        Task<PagedResult<Movie>> GetAllFilteredPagedAsync(
            MovieFilter filter,
            MovieIncludeOptions include,
            PagingParameters paging
        );

        /// <summary>
        /// Gets a movie by ID with the requested related data.
        /// </summary>
        /// <param name="id">The movie ID.</param>
        /// <param name="include">Related data to include.</param>
        /// <param name="trackChanges">Whether to track changes to the movie.</param>
        /// <returns>The matching movie, or null if it does not exist.</returns>
        Task<Movie?> GetSingleAsync(int id, MovieIncludeOptions include, bool trackChanges);

        /// <summary>
        /// Gets a tracked movie with its genres, actors and details for updating.
        /// </summary>
        /// <param name="id">The movie ID.</param>
        /// <returns>The matching movie, or null if it does not exist.</returns>
        Task<Movie?> GetSingleForUpdateAsync(int id);

        /// <summary>
        /// Checks whether a movie exists.
        /// </summary>
        /// <param name="id">The movie ID.</param>
        /// <returns>True if the movie exists; otherwise, false.</returns>
        Task<bool> AnyAsync(int id);

        /// <summary>Checks whether another movie has the same normalized title.</summary>
        /// <param name="title">The title to compare.</param>
        /// <param name="excludeMovieId">An optional movie ID to exclude from the check.</param>
        /// <returns>True if another movie has the title; otherwise, false.</returns>
        Task<bool> AnyWithTitleAsync(string title, int? excludeMovieId = null);

        /// <summary>
        /// Adds a movie to the repository.
        /// </summary>
        /// <param name="movie">The movie to add.</param>
        void Add(Movie movie);

        /// <summary>
        /// Marks a movie as updated.
        /// </summary>
        /// <param name="movie">The movie to update.</param>
        void Update(Movie movie);

        /// <summary>
        /// Removes a movie from the repository.
        /// </summary>
        /// <param name="movie">The movie to remove.</param>
        void Remove(Movie movie);

        /// <summary>
        /// Removes movie-actor associations from the repository.
        /// </summary>
        /// <param name="movieActors">The associations to remove.</param>
        void RemoveMovieActors(IEnumerable<MovieActor> movieActors);

        /// <summary>
        /// Removes movie details from the repository.
        /// </summary>
        /// <param name="details">The details to remove.</param>
        void RemoveDetails(MovieDetails details);
    }
}
