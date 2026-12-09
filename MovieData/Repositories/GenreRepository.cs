using Microsoft.EntityFrameworkCore;
using MovieCore.DomainContracts;
using MovieCore.DTOs.Query;
using MovieCore.Models;

namespace MovieData.Repositories
{
    internal class GenreRepository(MovieApiContext context) : IGenreRepository
    {
        private readonly MovieApiContext _context = context;

        public async Task<IEnumerable<Genre>> GetAllGenresAsync()
        {
            var genres = await _context
                .Set<Genre>()
                .AsNoTracking()
                .OrderBy(genre => genre.GenreName)
                .ToListAsync();

            return genres;
        }

        public async Task<PagedResult<Genre>> GetAllGenresPagedAsync(PagingParameters paging)
        {
            IQueryable<Genre> query = _context.Set<Genre>().AsNoTracking();

            var totalItems = await query.CountAsync();
            var offset = ((long)paging.Page - 1) * paging.PageSize;

            var items =
                offset >= totalItems
                    ? []
                    : await query
                        .OrderBy(genre => genre.GenreName)
                        .Skip((int)offset)
                        .Take(paging.PageSize)
                        .ToListAsync();

            return new PagedResult<Genre>
            {
                Items = items,
                TotalItems = totalItems,
                CurrentPage = paging.Page,
                PageSize = paging.PageSize,
                TotalPages =
                    totalItems / paging.PageSize + (totalItems % paging.PageSize == 0 ? 0 : 1),
            };
        }

        public async Task<Genre?> GetSingleGenreAsync(int id, bool trackChanges)
        {
            var query = _context.Set<Genre>().Where(genre => genre.Id == id);

            return await (trackChanges ? query : query.AsNoTracking()).FirstOrDefaultAsync();
        }

        public async Task<IEnumerable<Genre>> GetGenresForMovieAsync(int[] genreIds)
        {
            var genres = await _context
                .Set<Genre>()
                .Where(genre => genreIds.Contains(genre.Id))
                .ToListAsync();

            return genres;
        }

        public void Add(Genre genre)
        {
            throw new NotImplementedException();
        }

        public void Update(Genre genre)
        {
            throw new NotImplementedException();
        }

        public void Remove(Genre genre)
        {
            throw new NotImplementedException();
        }

        public Task<bool> AnyWithNameAsync(string genreName, int? excludeGenreId = null)
        {
            var normalizedName = genreName.ToLower();

            return _context
                .Set<Genre>()
                .AnyAsync(genre =>
                    genre.GenreName.ToLower() == normalizedName
                    && (!excludeGenreId.HasValue || genre.Id != excludeGenreId.Value)
                );
        }
    }
}
