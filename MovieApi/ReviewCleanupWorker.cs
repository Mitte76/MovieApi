using MovieCore.DomainContracts;
using MovieServices.Reviews;

namespace MovieApi
{
    public class ReviewCleanupWorker(IServiceScopeFactory scopeFactory, ILogger<ReviewCleanupWorker> logger) : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(TimeSpan.FromMinutes(10));
            // Disposing the timer ends the wait without a cancellation exception during shutdown.
            using var registration = stoppingToken.Register(timer.Dispose);
            while (await timer.WaitForNextTickAsync())
            {
                try
                {
                    using var scope = scopeFactory.CreateScope();
                    var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
                    var count = await new ReviewCleanupService(unitOfWork).RemoveExcessReviewsAsync(stoppingToken);
                    if (count > 0)
                    {
                        logger.LogInformation("Removed {Count} excess reviews.", count);
                    }
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception exception)
                {
                    logger.LogError(exception, "Failed to remove excess reviews; the next scheduled run will retry.");
                }
            }
        }
    }
}
