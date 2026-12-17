using MovieCore.DomainContracts;
using MovieCore.DTOs.Query;

namespace MovieServices.Reviews
{
    public class ReviewCleanupService(IUnitOfWork unitOfWork, TimeProvider? clock = null)
    {
        private readonly TimeProvider _clock = clock ?? TimeProvider.System;

        public async Task<int> RemoveExcessReviewsAsync(CancellationToken cancellationToken = default)
        {
            var movieIds = await unitOfWork.Reviews.GetMovieIdsWithMoreThanAsync(5);
            var removed = 0;
            foreach (var movieId in movieIds)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await using var transaction = await unitOfWork.BeginMovieReviewTransactionAsync(movieId);
                var movie = await unitOfWork.Movies.GetSingleAsync(movieId, new MovieIncludeOptions(), false);
                if (movie is not null)
                {
                    var limit = ReviewLimit.ForMovie(movie.ReleaseDate, ReviewLimit.Today(_clock));
                    var excess = await unitOfWork.Reviews.GetExcessForMovieAsync(movieId, limit);
                    foreach (var review in excess)
                    {
                        unitOfWork.Reviews.Remove(review);
                        removed++;
                    }
                    if (excess.Count > 0)
                    {
                        await unitOfWork.CompleteAsync();
                    }
                }
                await transaction.CommitAsync();
            }
            return removed;
        }
    }
}
