using MovieCore.Models;

namespace MovieCore.DomainContracts
{
    public interface IGenreRepository
    {
        Task<IEnumerable<Genre>> GetGenresForMovieAsync(int[] genreIds);
    }
}
