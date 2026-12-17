using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using MovieApi;

namespace MovieApiTests;

public class ReviewCleanupWorkerTests
{
    [Fact]
    public async Task Cancellation_StopsWaitingWorkerNormally()
    {
        using var services = new ServiceCollection().BuildServiceProvider();
        using var worker = new TestWorker(services.GetRequiredService<IServiceScopeFactory>());
        using var cancellation = new CancellationTokenSource();
        var execution = worker.RunAsync(cancellation.Token);
        Assert.False(execution.IsCompleted);

        cancellation.Cancel();

        await execution.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.True(execution.IsCompletedSuccessfully);
    }

    [Fact]
    public async Task AlreadyCancelledToken_StopsWorkerNormally()
    {
        using var services = new ServiceCollection().BuildServiceProvider();
        using var worker = new TestWorker(services.GetRequiredService<IServiceScopeFactory>());
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        var execution = worker.RunAsync(cancellation.Token);

        await execution.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.True(execution.IsCompletedSuccessfully);
    }

    private sealed class TestWorker(IServiceScopeFactory scopeFactory)
        : ReviewCleanupWorker(scopeFactory, NullLogger<ReviewCleanupWorker>.Instance)
    {
        public Task RunAsync(CancellationToken token) => ExecuteAsync(token);
    }
}
