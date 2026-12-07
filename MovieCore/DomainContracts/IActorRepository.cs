using MovieCore.Models;

namespace MovieCore.DomainContracts
{
    public interface IActorRepository
    {
        Task<IEnumerable<Actor>> GetActorsForMovieAsync(int[] actorIds);
    }
}
