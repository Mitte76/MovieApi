using MovieCore.DTOs.Query;
using MovieCore.Models;

namespace MovieCore.DomainContracts
{
    public interface IMovieRepository
    {
        Task<IEnumerable<Movie>> GetAllFilteredAsync(
            MovieFilter filter,
            MovieIncludeOptions include,
            PagingParameters paging
        );

        Task<Movie?> GetAsync(int id, MovieIncludeOptions include);
        Task<Movie?> GetForUpdateAsync(int id);
        Task<bool> AnyAsync(int id);
        void Add(Movie movie);
        void Update(Movie movie);
        void Remove(Movie movie);

        void RemoveMovieActors(IEnumerable<MovieActor> movieActors);

        void RemoveDetails(MovieDetails details);
    }
}
