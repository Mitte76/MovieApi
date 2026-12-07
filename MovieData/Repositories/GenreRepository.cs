using Microsoft.EntityFrameworkCore;
using MovieCore.DomainContracts;
using MovieCore.Models;

namespace MovieData.Repositories
{
    internal class GenreRepository(MovieApiContext context) : IGenreRepository
    {
        private readonly MovieApiContext _context = context;

        public async Task<IEnumerable<Genre>> GetGenresForMovieAsync(int[] genreIds)
        {
            var genres = await _context
                .Set<Genre>()
                .Where(genre => genreIds.Contains(genre.Id))
                .ToListAsync();

            return genres;
        }
    }
}
