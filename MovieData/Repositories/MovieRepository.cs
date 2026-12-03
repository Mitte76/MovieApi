using Microsoft.EntityFrameworkCore;
using MovieCore.DomainContracts;
using MovieCore.Models;

namespace MovieData.Repositories
{
    public class MovieRepository(MovieApiContext context) : IMovieRepository
    {
        private readonly MovieApiContext _context = context;

        public void Add(Movie movie)
        {
            _context.Movies.Add(movie);
        }

        public Task<bool> AnyAsync(int id)
        {
            return _context.Movies.AnyAsync(movie => movie.Id == id);
        }

        public async Task<IEnumerable<Movie>> GetAllAsync()
        {
            return await _context.Movies.ToListAsync();
        }

        public Task<Movie?> GetAsync(int id)
        {
            return _context.Movies.FirstOrDefaultAsync(movie => movie.Id == id);
        }

        public async Task<IEnumerable<Movie>> GetFilteredAsync(
            string? genre,
            string? year,
            string? actor,
            bool includeDetails,
            bool includeReviews,
            bool includeActors,
            bool includeRoles,
            bool includeGenre
        )
        {
            IQueryable<Movie> query = _context.Movies.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(genre))
            {
                var genreFilter = genre.Trim();
                query = query.Where(movie =>
                    movie.Genres.Any(movieGenre => movieGenre.GenreName == genreFilter)
                );
            }

            if (!string.IsNullOrWhiteSpace(actor))
            {
                var actorFilter = actor.Trim();
                query = query.Where(movie =>
                    movie.MovieActors.Any(movieActor => movieActor.Actor.Name == actorFilter)
                );
            }

            if (!string.IsNullOrWhiteSpace(year))
            {
                var yearFilter = year.Trim();
                query = query.Where(movie => movie.Year == yearFilter);
            }

            if (includeDetails)
            {
                query = query.Include(movie => movie.Details);
            }

            if (includeReviews)
            {
                query = query.Include(movie => movie.Reviews);
            }

            if (includeRoles || includeActors)
            {
                query = query
                    .Include(movie => movie.MovieActors)
                        .ThenInclude(movieActor => movieActor.Actor);
            }

            if (includeGenre)
            {
                query = query.Include(movie => movie.Genres);
            }

            var movies = await query.ToListAsync();

            return movies;
        }

        public void Remove(Movie movie)
        {
            _context.Remove(movie);
        }

        public void Update(Movie movie)
        {
            _context.Movies.Update(movie);
        }

        // Här ska de övriga metoderna från IMovieRepository implementeras.
    }
}
