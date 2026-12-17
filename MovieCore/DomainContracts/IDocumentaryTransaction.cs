namespace MovieCore.DomainContracts
{
    public interface IDocumentaryTransaction : IAsyncDisposable
    {
        Task CommitAsync();
    }
}
