using MovieCore.DTOs.Query;
using MovieCore.Models;

namespace MovieCore.DomainContracts
{
    /// <summary>
    /// Provides access to genres.
    /// </summary>
    public interface IGenreRepository
    {
        /// <summary>
        /// Gets all genres ordered by name without pagination.
        /// </summary>
        /// <returns>All genres.</returns>
        Task<IEnumerable<Genre>> GetAllGenresAsync();

        /// <summary>
        /// Gets a page of genres ordered by name and its paging metadata.
        /// </summary>
        /// <param name="paging">The requested page and page size.</param>
        /// <returns>The requested page of genres and its metadata.</returns>
        Task<PagedResult<Genre>> GetAllGenresPagedAsync(PagingParameters paging);

        /// <summary>
        /// Gets a genre by ID.
        /// </summary>
        /// <param name="id">The genre ID.</param>
        /// <param name="trackChanges">Whether to track changes to the genre.</param>
        /// <returns>The matching genre, or null if it does not exist.</returns>
        Task<Genre?> GetSingleGenreAsync(int id, bool trackChanges);

        /// <summary>
        /// Gets the genres matching the specified IDs for a movie.
        /// </summary>
        /// <param name="genreIds">The genre IDs to find.</param>
        /// <returns>The matching genres.</returns>
        Task<IEnumerable<Genre>> GetGenresForMovieAsync(int[] genreIds);

        /// <summary>
        /// Checks whether a genre with the specified name exists.
        /// </summary>
        /// <param name="genreName">The genre name to find.</param>
        /// <param name="excludeGenreId">An optional genre ID to exclude from the check.</param>
        /// <returns>True if a matching genre exists; otherwise, false.</returns>
        Task<bool> AnyWithNameAsync(string genreName, int? excludeGenreId = null);

        /// <summary>Checks whether movies in a genre violate documentary limits.</summary>
        /// <param name="genreId">The genre ID.</param>
        /// <returns>True if any movie exceeds the limits; otherwise, false.</returns>
        Task<bool> HasMoviesExceedingDocumentaryLimitsAsync(int genreId);

        /// <summary>
        /// Adds a genre to the repository.
        /// </summary>
        /// <param name="genre">The genre to add.</param>
        void Add(Genre genre);

        /// <summary>
        /// Removes a genre from the repository.
        /// </summary>
        /// <param name="genre">The genre to remove.</param>
        void Remove(Genre genre);
    }
}
