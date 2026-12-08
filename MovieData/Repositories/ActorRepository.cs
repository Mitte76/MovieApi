using Microsoft.EntityFrameworkCore;
using MovieCore.DomainContracts;
using MovieCore.Models;

namespace MovieData.Repositories
{
    internal class ActorRepository(MovieApiContext context) : IActorRepository
    {
        private readonly MovieApiContext _context = context;

        public void Add(Actor actor)
        {
            _context.Actors.Add(actor);
        }

        public async Task<Actor?> GetActorAsync(
            int actorId,
            bool trackChanges,
            bool includeMovies = false
        )
        {
            IQueryable<Actor> query = _context.Actors;

            if (!trackChanges)
            {
                query = query.AsNoTracking();
            }

            if (includeMovies)
            {
                query = query
                    .Include(actor => actor.MovieActors)
                        .ThenInclude(movieActor => movieActor.Movie)
                            .ThenInclude(movie => movie.Genres);
            }

            return await query.FirstOrDefaultAsync(actor => actor.Id == actorId);
        }

        //.AsNoTracking()
        public async Task<IEnumerable<Actor>> GetActorsForMovieAsync(int[] actorIds)
        {
            var actors = await _context
                .Set<Actor>()
                .Where(actor => actorIds.Contains(actor.Id))
                .ToListAsync();

            return actors;
        }

        public async Task<IEnumerable<Actor>> GetAllAsync(bool includeMovies)
        {
            IQueryable<Actor> query = _context.Actors.AsNoTracking();

            if (includeMovies)
            {
                query = query
                    .Include(actor => actor.MovieActors)
                        .ThenInclude(movieActor => movieActor.Movie)
                            .ThenInclude(movie => movie.Genres);
            }
            var actors = await query.ToListAsync();

            return actors;
        }

        public void Remove(Actor actor)
        {
            _context.Actors.Remove(actor);
        }

        public Task<bool> AnyAsync(int id)
        {
            return _context.Actors.AnyAsync(actor => actor.Id == id);
        }
    }
}
