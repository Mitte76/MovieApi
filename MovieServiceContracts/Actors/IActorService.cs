using MovieCore.DTOs.Create;
using MovieCore.DTOs.Query;
using MovieCore.DTOs.Read;
using MovieCore.DTOs.Update;

namespace MovieServiceContracts.Actors
{
    /// <summary>
    /// Defines operations for managing actors.
    /// </summary>
    public interface IActorService
    {
        /// <summary>
        /// Gets actors, optionally including their movies.
        /// </summary>
        /// <param name="includeMovies">Whether to include each actor's movies.</param>
        /// <returns>The actors as detailed DTOs.</returns>
        Task<IEnumerable<ActorDetailedDto>> GetActorsAsync(bool includeMovies);

        /// <summary>
        /// Gets a page of actors, optionally including their movies.
        /// </summary>
        /// <param name="includeMovies">Whether to include each actor's movies.</param>
        /// <param name="paging">The requested page and page size.</param>
        /// <returns>The actors and paging metadata.</returns>
        Task<PagedResult<ActorDetailedDto>> GetActorsPagedAsync(
            bool includeMovies,
            PagingParameters paging
        );

        /// <summary>
        /// Gets an actor by ID, optionally including their movies.
        /// </summary>
        /// <param name="id">The actor ID.</param>
        /// <param name="includeMovies">Whether to include the actor's movies.</param>
        /// <returns>The actor, or null if it does not exist.</returns>
        Task<ActorDetailedDto?> GetActorAsync(int id, bool includeMovies);

        /// <summary>
        /// Creates an actor from the supplied data.
        /// </summary>
        /// <param name="dto">The actor data to create.</param>
        /// <returns>The created actor.</returns>
        Task<ActorDto> CreateActorAsync(ActorCreateDto dto);

        /// <summary>
        /// Updates an existing actor.
        /// </summary>
        /// <param name="id">The actor ID.</param>
        /// <param name="dto">The updated actor data.</param>
        /// <returns>True if the actor was updated; otherwise, false if it was not found.</returns>
        Task<bool> UpdateActorAsync(int id, ActorUpdateDto dto);

        /// <summary>
        /// Deletes an existing actor.
        /// </summary>
        /// <param name="id">The actor ID.</param>
        /// <returns>True if the actor was deleted; otherwise, false if it was not found.</returns>
        Task<bool> DeleteActorAsync(int id);
    }
}
