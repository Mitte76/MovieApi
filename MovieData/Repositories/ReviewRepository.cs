using Microsoft.EntityFrameworkCore;
using MovieCore.DomainContracts;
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

        public async Task<Review?> GetAsync(int id, bool trackChanges)
        {
            var query = _context.Reviews.Where(review => review.Id == id);

            return await (trackChanges ? query : query.AsNoTracking()).FirstOrDefaultAsync();
        }

        public Task<bool> AnyAsync(int id)
        {
            return _context.Reviews.AnyAsync(review => review.Id == id);
        }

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
