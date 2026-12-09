using MovieCore.DTOs.Query;
using MovieCore.Models;

namespace MovieCore.DomainContracts
{
    public interface IMovieRepository
    {
        Task<IEnumerable<Movie>> GetAllFilteredAsync(
            MovieFilter filter,
            MovieIncludeOptions include,
            PagingParameters? paging = null
        );

        Task<Movie?> GetSingleAsync(int id, MovieIncludeOptions include, bool trackChanges);
        Task<Movie?> GetSingleForUpdateAsync(int id);
        Task<bool> AnyAsync(int id);
        void Add(Movie movie);
        void Update(Movie movie);
        void Remove(Movie movie);

        void RemoveMovieActors(IEnumerable<MovieActor> movieActors);

        void RemoveDetails(MovieDetails details);
    }
}
