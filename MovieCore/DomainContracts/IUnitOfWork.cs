namespace MovieCore.DomainContracts
{
    public interface IUnitOfWork
    {
        IMovieRepository Movies { get; }
        IGenreRepository Genres { get; }
        IActorRepository Actors { get; }
        IReviewRepository Reviews { get; }
        Task<IMovieReviewTransaction> BeginMovieReviewTransactionAsync(int movieId);
        Task<IDocumentaryTransaction> BeginDocumentaryTransactionAsync();
        Task CompleteAsync();
    }
}
