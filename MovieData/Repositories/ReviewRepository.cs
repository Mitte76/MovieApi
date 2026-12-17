using Microsoft.EntityFrameworkCore;
using MovieCore.DomainContracts;
using MovieCore.DTOs.Query;
using MovieCore.Models;

namespace MovieData.Repositories
{
    internal class ReviewRepository(MovieApiContext context) : IReviewRepository
    {
        private readonly MovieApiContext _context = context;

        public async Task<IEnumerable<Review>> GetAllAsync()
        {
            return await _context.Reviews.AsNoTracking().ToListAsync();
        }

        public Task<PagedResult<Review>> GetAllPagedAsync(PagingParameters paging) =>
            GetPageAsync(_context.Reviews.AsNoTracking(), paging);

        public async Task<IEnumerable<Review>> GetForMovieAsync(int movieId) =>
            await _context.Reviews.AsNoTracking().Where(review => review.MovieId == movieId)
                .OrderBy(review => review.Id).ToListAsync();

        public Task<PagedResult<Review>> GetForMoviePagedAsync(int movieId, PagingParameters paging) =>
            GetPageAsync(_context.Reviews.AsNoTracking().Where(review => review.MovieId == movieId), paging);

        private static async Task<PagedResult<Review>> GetPageAsync(IQueryable<Review> query, PagingParameters paging)
        {
            var totalItems = await query.CountAsync();
            var offset = ((long)paging.Page - 1) * paging.PageSize;

            var items =
                offset >= totalItems
                    ? []
                    : await query
                        .OrderBy(review => review.Id)
                        .Skip((int)offset)
                        .Take(paging.PageSize)
                        .ToListAsync();

            return new PagedResult<Review>
            {
                Items = items,
                TotalItems = totalItems,
                CurrentPage = paging.Page,
                PageSize = paging.PageSize,
                TotalPages =
                    totalItems / paging.PageSize + (totalItems % paging.PageSize == 0 ? 0 : 1),
            };
        }

        public async Task<Review?> GetAsync(int id, bool trackChanges)
        {
            var query = _context.Reviews.Where(review => review.Id == id);

            return await (trackChanges ? query : query.AsNoTracking()).FirstOrDefaultAsync();
        }

        public Task<bool> AnyAsync(int id)
        {
            return _context.Reviews.AnyAsync(review => review.Id == id);
        }

        public Task<int> CountForMovieAsync(int movieId) =>
            _context.Reviews.CountAsync(review => review.MovieId == movieId);

        public async Task<IReadOnlyList<int>> GetMovieIdsWithMoreThanAsync(int count) =>
            await _context.Reviews.GroupBy(review => review.MovieId)
                .Where(group => group.Count() > count)
                .Select(group => group.Key)
                .ToListAsync();

        public async Task<IReadOnlyList<Review>> GetExcessForMovieAsync(int movieId, int limit) =>
            await _context.Reviews.Where(review => review.MovieId == movieId)
                .OrderByDescending(review => review.Id)
                .Skip(limit)
                .ToListAsync();

        public void Add(Review review)
        {
            _context.Reviews.Add(review);
        }

        public void Update(Review review)
        {
            _context.Reviews.Update(review);
        }

        public void Remove(Review review)
        {
            _context.Reviews.Remove(review);
        }
    }
}
