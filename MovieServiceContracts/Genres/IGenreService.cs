using MovieCore.DTOs.Create;
using MovieCore.DTOs.Query;
using MovieCore.DTOs.Read;
using MovieServiceContracts.Results;

namespace MovieServiceContracts.Genres
{
    /// <summary>
    /// Defines operations for managing genres.
    /// </summary>
    public interface IGenreService
    {
        /// <summary>
        /// Gets all genres.
        /// </summary>
        /// <returns>The genres.</returns>
        Task<IEnumerable<GenreDto>> GetGenresAsync();

        /// <summary>
        /// Gets a page of genres.
        /// </summary>
        /// <param name="paging">The requested page and page size.</param>
        /// <returns>The genres and paging metadata.</returns>
        Task<PagedResult<GenreDto>> GetGenresPagedAsync(PagingParameters paging);

        /// <summary>
        /// Gets a genre by ID.
        /// </summary>
        /// <param name="id">The genre ID.</param>
        /// <returns>The genre, or null if it does not exist.</returns>
        Task<GenreDto?> GetGenreAsync(int id);

        /// <summary>
        /// Creates a genre from the supplied data.
        /// </summary>
        /// <param name="dto">The genre data to create.</param>
        /// <returns>A successful result containing the created genre, or a validation error.</returns>
        Task<ServiceResult<GenreDto>> CreateGenreAsync(GenreCreateDto dto);

        /// <summary>
        /// Updates an existing genre.
        /// </summary>
        /// <param name="id">The genre ID.</param>
        /// <param name="dto">The updated genre data.</param>
        /// <returns>A successful result containing true, or an error if the genre is missing or the data is invalid.</returns>
        Task<ServiceResult<bool>> UpdateGenreAsync(int id, GenreCreateDto dto);

        /// <summary>
        /// Deletes an existing genre.
        /// </summary>
        /// <param name="id">The genre ID.</param>
        /// <returns>A successful result containing true, or a not-found error.</returns>
        Task<ServiceResult<bool>> DeleteGenreAsync(int id);
    }
}
