using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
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

        public async Task<IMovieReviewTransaction> BeginMovieReviewTransactionAsync(int movieId)
        {
            var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                await _context.Database.ExecuteSqlInterpolatedAsync(
                    $"SELECT [Id] FROM [Movies] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {movieId}"
                );
                return new MovieReviewTransaction(transaction);
            }
            catch
            {
                await transaction.DisposeAsync();
                throw;
            }
        }

        public async Task CompleteAsync()
        {
            await _context.SaveChangesAsync();
        }

        private sealed class MovieReviewTransaction(IDbContextTransaction transaction) : IMovieReviewTransaction
        {
            public Task CommitAsync() => transaction.CommitAsync();
            public ValueTask DisposeAsync() => transaction.DisposeAsync();
        }
    }
}
