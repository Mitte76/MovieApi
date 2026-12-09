using MovieCore.Models;

namespace MovieCore.DomainContracts
{
    public interface IGenreRepository
    {
        Task<IEnumerable<Genre>> GetAllGenresAsync();
        Task<Genre?> GetSingleGenreAsync(int id, bool trackChanges);
        Task<IEnumerable<Genre>> GetGenresForMovieAsync(int[] genreIds);
        Task<bool> AnyWithNameAsync(string genreName, int? excludeGenreId = null);
        void Add(Genre genre);
        void Update(Genre genre);
        void Remove(Genre genre);
    }
}
