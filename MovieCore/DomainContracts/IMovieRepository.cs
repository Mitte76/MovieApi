using MovieCore.Models;

namespace MovieCore.DomainContracts
{
    public interface IMovieRepository
    {
        Task<IEnumerable<Movie>> GetAllAsync();
        Task<IEnumerable<Movie>> GetFilteredAsync(
            string? genre,
            string? year,
            string? actor,
            bool includeDetails,
            bool includeReviews,
            bool includeActors,
            bool includeRoles,
            bool includeGenre
        );
        Task<Movie?> GetAsync(int id);
        Task<bool> AnyAsync(int id);
        void Add(Movie movie);
        void Update(Movie movie);
        void Remove(Movie movie);
    }
}
