namespace MovieCore.DomainContracts
{
    /// <summary>Represents a transaction that protects documentary business-rule checks.</summary>
    public interface IDocumentaryTransaction : IAsyncDisposable
    {
        /// <summary>Commits the transaction.</summary>
        /// <returns>A task that represents the commit operation.</returns>
        Task CommitAsync();
    }
}
