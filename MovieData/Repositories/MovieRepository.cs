using Microsoft.EntityFrameworkCore;
using MovieCore.DomainContracts;
using MovieCore.DTOs.Query;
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

        public async Task<Movie?> GetSingleAsync(
            int id,
            MovieIncludeOptions include,
            bool trackChanges
        )
        {
            IQueryable<Movie> query = trackChanges ? _context.Movies : _context.Movies.AsNoTracking();

            if (include.ShowDetails || include.ShowAll)
            {
                query = query.Include(movie => movie.Details);
            }

            if (include.ShowReviews || include.ShowAll)
            {
                query = query.Include(movie => movie.Reviews);
            }

            if (include.ShowRoles || include.ShowActors || include.ShowAll)
            {
                query = query
                    .Include(movie => movie.MovieActors)
                        .ThenInclude(movieActor => movieActor.Actor);
            }

            if (include.ShowGenre || include.ShowAll)
            {
                query = query.Include(movie => movie.Genres);
            }

            var movie = await query.FirstOrDefaultAsync(movie => movie.Id == id);

            return movie;
            //if (movie == null)
            //{
            //    return NotFound();
            //}

            //return _context.Movies.FirstOrDefaultAsync(movie => movie.Id == id);
        }

        public async Task<Movie?> GetSingleForUpdateAsync(int id)
        {
            var movie = await _context
                .Movies.Include(movie => movie.Genres)
                .Include(movie => movie.MovieActors)
                    .ThenInclude(movieActor => movieActor.Actor)
                .Include(movie => movie.Details)
                .FirstOrDefaultAsync(movie => movie.Id == id);

            return movie;
        }

        public async Task<IEnumerable<Movie>> GetAllFilteredAsync(
            MovieFilter filter,
            MovieIncludeOptions include,
            PagingParameters? paging
        )
        {
            IQueryable<Movie> query = _context.Movies.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(filter.Genre))
            {
                var genreFilter = filter.Genre.Trim();
                query = query.Where(movie =>
                    movie.Genres.Any(movieGenre => movieGenre.GenreName == genreFilter)
                );
            }

            if (!string.IsNullOrWhiteSpace(filter.Actor))
            {
                var actorFilter = filter.Actor.Trim();
                query = query.Where(movie =>
                    movie.MovieActors.Any(movieActor => movieActor.Actor.Name == actorFilter)
                );
            }

            if (!string.IsNullOrWhiteSpace(filter.Year))
            {
                var yearFilter = filter.Year.Trim();
                query = query.Where(movie => movie.Year == yearFilter);
            }

            if (include.ShowDetails || include.ShowAll)
            {
                query = query.Include(movie => movie.Details);
            }

            if (include.ShowReviews || include.ShowAll)
            {
                query = query.Include(movie => movie.Reviews);
            }

            if (include.ShowRoles || include.ShowActors || include.ShowAll)
            {
                query = query
                    .Include(movie => movie.MovieActors)
                        .ThenInclude(movieActor => movieActor.Actor);
            }

            if (include.ShowGenre || include.ShowAll)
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

        public void RemoveMovieActors(IEnumerable<MovieActor> movieActors)
        {
            _context.MovieActors.RemoveRange(movieActors);
        }

        public void RemoveDetails(MovieDetails details)
        {
            _context.Remove(details);
        }

        public void Update(Movie movie)
        {
            _context.Movies.Update(movie);
        }
    }
}
