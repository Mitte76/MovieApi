using MovieCore.DomainContracts;
using MovieServiceContracts;
using MovieServiceContracts.Actors;
using MovieServiceContracts.Genres;
using MovieServiceContracts.Movies;
using MovieServiceContracts.Reviews;
using MovieServices.Actors;
using MovieServices.Genres;
using MovieServices.Movies;
using MovieServices.Reviews;

namespace MovieServices
{
    /// <summary>
    /// Provides access to services that share a unit of work.
    /// </summary>
    /// <param name="unitOfWork">The unit of work used by the services.</param>
    public class ServiceManager(IUnitOfWork unitOfWork) : IServiceManager
    {
        /// <inheritdoc />
        public IMovieService Movies { get; } = new MovieService(unitOfWork);
        /// <inheritdoc />
        public IActorService Actors { get; } = new ActorService(unitOfWork);
        /// <inheritdoc />
        public IReviewService Reviews { get; } = new ReviewsService(unitOfWork);
        /// <inheritdoc />
        public IGenreService Genres { get; } = new GenreService(unitOfWork);
    }
}
