using Microsoft.EntityFrameworkCore;
using MovieCore.DomainContracts;
using MovieCore.DTOs.Query;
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
            IQueryable<Actor> query = BuildQuery(includeMovies);
            var actors = await query.ToListAsync();

            return actors;
        }

        public async Task<PagedResult<Actor>> GetAllPagedAsync(
            bool includeMovies,
            PagingParameters paging
        )
        {
            IQueryable<Actor> query = BuildQuery(includeMovies);
            var totalItems = await query.CountAsync();
            var offset = ((long)paging.Page - 1) * paging.PageSize;

            var items =
                offset >= totalItems
                    ? []
                    : await query
                        .OrderBy(actor => actor.Id)
                        .Skip((int)offset)
                        .Take(paging.PageSize)
                        .ToListAsync();

            return new PagedResult<Actor>
            {
                Items = items,
                TotalItems = totalItems,
                CurrentPage = paging.Page,
                PageSize = paging.PageSize,
                TotalPages =
                    totalItems / paging.PageSize + (totalItems % paging.PageSize == 0 ? 0 : 1),
            };
        }

        public void Remove(Actor actor)
        {
            _context.Actors.Remove(actor);
        }

        public Task<bool> AnyAsync(int id)
        {
            return _context.Actors.AnyAsync(actor => actor.Id == id);
        }

        private IQueryable<Actor> BuildQuery(bool includeMovies)
        {
            IQueryable<Actor> query = _context.Actors.AsNoTracking();

            if (includeMovies)
            {
                query = query
                    .Include(actor => actor.MovieActors)
                        .ThenInclude(movieActor => movieActor.Movie)
                            .ThenInclude(movie => movie.Genres);
            }

            return query;
        }
    }
}
