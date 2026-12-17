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

        public Task<bool> AnyWithTitleAsync(string title, int? excludeMovieId = null) =>
            _context.Movies.AnyAsync(movie =>
                EF.Property<string>(movie, "NormalizedTitle") == title.Trim(' ')
                && (!excludeMovieId.HasValue || movie.Id != excludeMovieId.Value));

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
            IQueryable<Movie> query = trackChanges
                ? _context.Movies
                : _context.Movies.AsNoTracking();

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
            MovieIncludeOptions include
        )
        {
            return await BuildFilteredQuery(filter, include).ToListAsync();
        }

        /// <inheritdoc />
        public async Task<PagedResult<Movie>> GetAllFilteredPagedAsync(
            MovieFilter filter,
            MovieIncludeOptions include,
            PagingParameters paging
        )
        {
            var query = BuildFilteredQuery(filter, include);
            var totalItems = await query.CountAsync();
            var offset = ((long)paging.Page - 1) * paging.PageSize;

            var items =
                offset >= totalItems
                    ? []
                    : await query
                        .OrderBy(movie => movie.Id)
                        .Skip((int)offset)
                        .Take(paging.PageSize)
                        .ToListAsync();

            return new PagedResult<Movie>
            {
                Items = items,
                TotalItems = totalItems,
                CurrentPage = paging.Page,
                PageSize = paging.PageSize,
                TotalPages =
                    totalItems / paging.PageSize + (totalItems % paging.PageSize == 0 ? 0 : 1),
            };
        }

        private IQueryable<Movie> BuildFilteredQuery(
            MovieFilter filter,
            MovieIncludeOptions include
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
                if (
                    int.TryParse(yearFilter, out var year)
                    && year >= 1
                    && year <= 9999
                    && yearFilter == year.ToString("D4", System.Globalization.CultureInfo.InvariantCulture)
                )
                {
                    query = query.Where(movie => movie.ReleaseDate.Year == year);
                }
                else
                {
                    query = query.Where(movie => false);
                }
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

            return query;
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
