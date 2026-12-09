using MovieCore.DTOs.Query;
using MovieCore.Models;

namespace MovieCore.DomainContracts
{
    public interface IActorRepository
    {
        Task<IEnumerable<Actor>> GetActorsForMovieAsync(int[] actorIds);
        Task<Actor?> GetActorAsync(int actorId, bool trackChanges, bool includeMovies = false);
        Task<IEnumerable<Actor>> GetAllAsync(bool includeMovies);
        Task<PagedResult<Actor>> GetAllPagedAsync(bool includeMovies, PagingParameters paging);
        void Add(Actor actor);
        void Remove(Actor actor);
        Task<bool> AnyAsync(int id);
    }
}
