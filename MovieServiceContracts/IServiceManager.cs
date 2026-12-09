using MovieServiceContracts.Actors;
using MovieServiceContracts.Genres;
using MovieServiceContracts.Movies;
using MovieServiceContracts.Reviews;

namespace MovieServiceContracts
{
    /// <summary>
    /// Provides access to the application services.
    /// </summary>
    public interface IServiceManager
    {
        /// <summary>Gets the movie service.</summary>
        IMovieService Movies { get; }

        /// <summary>Gets the actor service.</summary>
        IActorService Actors { get; }

        /// <summary>Gets the review service.</summary>
        IReviewService Reviews { get; }

        /// <summary>Gets the genre service.</summary>
        IGenreService Genres { get; }
    }
}
