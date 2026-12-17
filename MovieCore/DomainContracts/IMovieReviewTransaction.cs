namespace MovieCore.DomainContracts
{
    /// <summary>Represents a transaction that serializes review creation for one movie.</summary>
    public interface IMovieReviewTransaction : IAsyncDisposable
    {
        /// <summary>Commits the transaction.</summary>
        /// <returns>A task that represents the commit operation.</returns>
        Task CommitAsync();
    }
}
