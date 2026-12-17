namespace MovieCore.DomainContracts
{
    /// <summary>Coordinates repository operations and database transactions.</summary>
    public interface IUnitOfWork
    {
        /// <summary>Gets the movie repository.</summary>
        IMovieRepository Movies { get; }

        /// <summary>Gets the genre repository.</summary>
        IGenreRepository Genres { get; }

        /// <summary>Gets the actor repository.</summary>
        IActorRepository Actors { get; }

        /// <summary>Gets the review repository.</summary>
        IReviewRepository Reviews { get; }

        /// <summary>Begins a transaction serialized for the specified movie's review limit.</summary>
        /// <param name="movieId">The movie ID.</param>
        /// <returns>The active review transaction.</returns>
        Task<IMovieReviewTransaction> BeginMovieReviewTransactionAsync(int movieId);

        /// <summary>Begins a transaction used to enforce documentary business rules.</summary>
        /// <returns>The active documentary transaction.</returns>
        Task<IDocumentaryTransaction> BeginDocumentaryTransactionAsync();

        /// <summary>Saves all pending repository changes.</summary>
        /// <returns>A task that represents the save operation.</returns>
        Task CompleteAsync();
    }
}
