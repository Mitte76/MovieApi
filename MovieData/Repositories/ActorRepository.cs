using Microsoft.EntityFrameworkCore;
using MovieCore.DomainContracts;
using MovieCore.Models;

namespace MovieData.Repositories
{
    internal class ActorRepository(MovieApiContext context) : IActorRepository
    {
        private readonly MovieApiContext _context = context;

        public async Task<Actor?> GetActorAsync(int actorId)
        {
            var actor = await _context.Actors.FindAsync(actorId);
            return actor;
        }

        public async Task<IEnumerable<Actor>> GetActorsForMovieAsync(int[] actorIds)
        {
            var actors = await _context
                .Set<Actor>()
                .Where(actor => actorIds.Contains(actor.Id))
                .ToListAsync();

            return actors;
        }
    }
}
