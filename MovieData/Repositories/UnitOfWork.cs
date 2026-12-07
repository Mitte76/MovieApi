using MovieCore.DomainContracts;

namespace MovieData.Repositories
{
    public class UnitOfWork(MovieApiContext context) : IUnitOfWork
    {
        private readonly MovieApiContext _context = context;

        public IMovieRepository Movies { get; } = new MovieRepository(context);
        public IGenreRepository Genres { get; } = new GenreRepository(context);
        public IActorRepository Actors { get; } = new ActorRepository(context);
        public IReviewRepository Reviews { get; } = new ReviewRepository(context);

        public async Task CompleteAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}
