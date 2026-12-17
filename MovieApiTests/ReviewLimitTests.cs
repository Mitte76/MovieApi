using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MovieCore.DTOs.Create;
using MovieCore.DTOs.Update;
using MovieCore.Models;
using MovieData;
using MovieData.Repositories;
using MovieServiceContracts.Results;
using MovieServices.Movies;
using MovieServices.Reviews;

namespace MovieApiTests;

public class ReviewLimitTests
{
    [Theory]
    [InlineData(2020, 1, 20, 10)]
    [InlineData(2020, 1, 21, 10)]
    [InlineData(2020, 1, 22, 5)]
    public void Limit_ChangesOnlyAfterTwentiethAnniversary(int year, int month, int day, int expected)
    {
        Assert.Equal(expected, ReviewLimit.ForMovie(new DateOnly(2000, 1, 21), new DateOnly(year, month, day)));
    }

    [Fact]
    public void Limit_HandlesLeapDayAndMaximumDate()
    {
        Assert.Equal(10, ReviewLimit.ForMovie(new DateOnly(2080, 2, 29), new DateOnly(2100, 2, 28)));
        Assert.Equal(5, ReviewLimit.ForMovie(new DateOnly(2080, 2, 29), new DateOnly(2100, 3, 1)));
        Assert.Equal(10, ReviewLimit.ForMovie(DateOnly.MaxValue, DateOnly.MaxValue));
    }

    [Theory]
    [InlineData(1990, 5)]
    [InlineData(2020, 10)]
    public async Task CreateMovie_RejectsTooManyEmbeddedReviews(int year, int limit)
    {
        var uow = new ServiceTestUnitOfWork();
        var dto = new MovieCreateDto
        {
            ReleaseDate = new DateOnly(year, 1, 1),
            Reviews = Enumerable.Range(0, limit + 1).Select(_ => new ReviewCreateDto()).ToList(),
        };

        var result = await new MovieService(uow).CreateMovieAsync(dto);

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, error => error.Type == ServiceErrorType.Validation && error.PropertyName == nameof(dto.Reviews));
        Assert.Null(uow.MovieRepository.Added);
        Assert.Equal(0, uow.SaveCount);
    }

    [Theory]
    [InlineData(1, 1990, 5)]
    [InlineData(2, 1990, 5)]
    [InlineData(1, 2020, 10)]
    [InlineData(2, 2020, 10)]
    public async Task ConcurrentCreates_AllowOnlyTheRemainingSlot(int version, int year, int limit)
    {
        var connectionString = TestDatabase.CreateConnectionString();
        var token = TestContext.Current.CancellationToken;
        try
        {
            await TestDatabase.CreateTestDatabaseAsync(connectionString);
            using var factory = TestApiFactory.CreateFactory(connectionString);
            using var client = factory.CreateClient();
            var options = new DbContextOptionsBuilder<MovieApiContext>().UseSqlServer(connectionString).Options;
            await using var context = new MovieApiContext(options);
            var movie = new Movie { Title = "Concurrent reviews", Duration = "90", ReleaseDate = new DateOnly(year, 1, 1) };
            movie.Reviews = Enumerable.Range(0, limit - 1).Select(i => new Review { Rating = 4, ReviewerName = $"Reviewer {i}", Comment = "Text" }).ToList();
            context.Movies.Add(movie);
            await context.SaveChangesAsync(token);

            var requests = Enumerable.Range(0, 8).Select(i => client.PostAsJsonAsync($"/api/v{version}/reviews", new ReviewCreateDto
            {
                MovieId = movie.Id, Rating = 5, ReviewerName = $"New {i}", Comment = "Text",
            }, token));
            var responses = await Task.WhenAll(requests);
            try
            {
                Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
                Assert.Equal(7, responses.Count(response => response.StatusCode == HttpStatusCode.BadRequest));
                var problem = await responses.First(response => response.StatusCode == HttpStatusCode.BadRequest).Content.ReadFromJsonAsync<ValidationProblemDetails>(token);
                Assert.NotNull(problem);
                Assert.True(problem.Errors.ContainsKey(nameof(ReviewCreateDto.MovieId)));
                Assert.Equal(limit, await context.Reviews.CountAsync(review => review.MovieId == movie.Id, token));
            }
            finally
            {
                foreach (var response in responses) response.Dispose();
            }
        }
        finally
        {
            await TestDatabase.DeleteTestDatabaseAsync(connectionString);
        }
    }

    [Fact]
    public async Task Cleanup_KeepsFiveNewestOnlyForMoviesPastAnniversary()
    {
        var connectionString = TestDatabase.CreateConnectionString();
        var token = TestContext.Current.CancellationToken;
        try
        {
            await TestDatabase.CreateTestDatabaseAsync(connectionString);
            var options = new DbContextOptionsBuilder<MovieApiContext>().UseSqlServer(connectionString).Options;
            await using var context = new MovieApiContext(options);
            var oldMovie = new Movie { Title = "Old", Duration = "90", ReleaseDate = new DateOnly(2000, 1, 20) };
            var anniversaryMovie = new Movie { Title = "Anniversary", Duration = "90", ReleaseDate = new DateOnly(2000, 1, 21) };
            foreach (var movie in new[] { oldMovie, anniversaryMovie })
            {
                movie.Reviews = Enumerable.Range(0, 7).Select(i => new Review { Rating = 4, ReviewerName = $"Reviewer {i}", Comment = "Text" }).ToList();
                context.Movies.Add(movie);
            }
            await context.SaveChangesAsync(token);
            var expected = oldMovie.Reviews.OrderByDescending(review => review.Id).Take(5).Select(review => review.Id).Order().ToArray();
            context.ChangeTracker.Clear();

            var cleanup = new ReviewCleanupService(new UnitOfWork(context), new FixedTimeProvider(new DateTimeOffset(2020, 1, 21, 12, 0, 0, TimeSpan.Zero)));
            Assert.Equal(2, await cleanup.RemoveExcessReviewsAsync(token));
            Assert.Equal(0, await cleanup.RemoveExcessReviewsAsync(token));
            Assert.Equal(expected, await context.Reviews.Where(review => review.MovieId == oldMovie.Id).OrderBy(review => review.Id).Select(review => review.Id).ToArrayAsync(token));
            Assert.Equal(7, await context.Reviews.CountAsync(review => review.MovieId == anniversaryMovie.Id, token));
        }
        finally
        {
            await TestDatabase.DeleteTestDatabaseAsync(connectionString);
        }
    }

    [Fact]
    public async Task EarlierReleaseDate_BlocksNewReviewsUntilCleanupRemovesOldest()
    {
        var connectionString = TestDatabase.CreateConnectionString();
        var token = TestContext.Current.CancellationToken;
        try
        {
            await TestDatabase.CreateTestDatabaseAsync(connectionString);
            using var factory = TestApiFactory.CreateFactory(connectionString);
            using var client = factory.CreateClient();
            var options = new DbContextOptionsBuilder<MovieApiContext>().UseSqlServer(connectionString).Options;
            await using var context = new MovieApiContext(options);
            var movie = new Movie { Title = "Date change", Duration = "90", ReleaseDate = new DateOnly(2020, 1, 1) };
            movie.Reviews = Enumerable.Range(0, 6).Select(i => new Review { Rating = 4, ReviewerName = $"Reviewer {i}", Comment = "Text" }).ToList();
            context.Movies.Add(movie);
            await context.SaveChangesAsync(token);
            var expected = movie.Reviews.OrderByDescending(review => review.Id).Take(5).Select(review => review.Id).Order().ToArray();
            context.ChangeTracker.Clear();

            using var update = await client.PutAsJsonAsync($"/api/v1/movies/{movie.Id}", new UpdateMovieDto
            {
                Title = movie.Title, Duration = movie.Duration, ReleaseDate = new DateOnly(1990, 1, 1),
            }, token);
            Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);
            using var create = await client.PostAsJsonAsync("/api/v1/reviews", new ReviewCreateDto
            {
                MovieId = movie.Id, Rating = 4, ReviewerName = "New", Comment = "Text",
            }, token);
            Assert.Equal(HttpStatusCode.BadRequest, create.StatusCode);

            var cleanup = new ReviewCleanupService(new UnitOfWork(context));
            Assert.Equal(1, await cleanup.RemoveExcessReviewsAsync(token));
            Assert.Equal(expected, await context.Reviews.Where(review => review.MovieId == movie.Id).OrderBy(review => review.Id).Select(review => review.Id).ToArrayAsync(token));
        }
        finally
        {
            await TestDatabase.DeleteTestDatabaseAsync(connectionString);
        }
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
