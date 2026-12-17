using MovieCore.DTOs.Query;
using MovieCore.Models;

namespace MovieCore.DomainContracts
{
    /// <summary>Provides access to actors and their movie associations.</summary>
    public interface IActorRepository
    {
        /// <summary>Gets actors matching the supplied IDs.</summary>
        /// <param name="actorIds">The actor IDs to retrieve.</param>
        /// <returns>The matching actors.</returns>
        Task<IEnumerable<Actor>> GetActorsForMovieAsync(int[] actorIds);

        /// <summary>Gets an actor by ID with optional tracking and movie inclusion.</summary>
        /// <param name="actorId">The actor ID.</param>
        /// <param name="trackChanges">Whether to track changes to the actor.</param>
        /// <param name="includeMovies">Whether to load the actor's movies.</param>
        /// <returns>The actor, or null if it does not exist.</returns>
        Task<Actor?> GetActorAsync(int actorId, bool trackChanges, bool includeMovies = false);

        /// <summary>Gets all actors, optionally including their movies.</summary>
        /// <param name="includeMovies">Whether to load movie associations.</param>
        /// <returns>The actors.</returns>
        Task<IEnumerable<Actor>> GetAllAsync(bool includeMovies);

        /// <summary>Gets a page of actors.</summary>
        /// <param name="includeMovies">Whether to load movie associations.</param>
        /// <param name="paging">The requested page and page size.</param>
        /// <returns>The actors and paging metadata.</returns>
        Task<PagedResult<Actor>> GetAllPagedAsync(bool includeMovies, PagingParameters paging);

        /// <summary>Adds an actor.</summary>
        /// <param name="actor">The actor to add.</param>
        void Add(Actor actor);

        /// <summary>Removes an actor.</summary>
        /// <param name="actor">The actor to remove.</param>
        void Remove(Actor actor);

        /// <summary>Checks whether an actor exists.</summary>
        /// <param name="id">The actor ID.</param>
        /// <returns>True if the actor exists; otherwise, false.</returns>
        Task<bool> AnyAsync(int id);
    }
}
