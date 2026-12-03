using MovieCore.DomainContracts;

namespace MovieData.Repositories
{
    public class UnitOfWork(MovieApiContext context) : IUnitOfWork
    {
        private readonly MovieApiContext _context = context;

        public IMovieRepository Movies { get; } = new MovieRepository(context);

        public async Task CompleteAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}
