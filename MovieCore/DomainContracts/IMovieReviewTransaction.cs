namespace MovieCore.DomainContracts
{
    public interface IMovieReviewTransaction : IAsyncDisposable
    {
        Task CommitAsync();
    }
}
