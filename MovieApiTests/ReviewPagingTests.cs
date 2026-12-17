using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using MovieCore.DTOs.Query;
using MovieCore.DTOs.Read;
using MovieCore.Models;
using MovieData;

namespace MovieApiTests
{
    public class ReviewPagingTests
    {
        [Fact]
        public async Task GetReviews_V2ReturnsPagesAndV1ReturnsAllReviews()
        {
            var connectionString = TestDatabase.CreateConnectionString();
            var cancellationToken = TestContext.Current.CancellationToken;

            try
            {
                await TestDatabase.CreateTestDatabaseAsync(connectionString);
                using var factory = TestApiFactory.CreateFactory(connectionString);
                using var client = factory.CreateClient();
                var options = new DbContextOptionsBuilder<MovieApiContext>()
                    .UseSqlServer(connectionString)
                    .Options;
                await using var context = new MovieApiContext(options);

                var movie = new Movie { Title = "Paging movie", ReleaseDate = new DateOnly(2020, 1, 1), Duration = "90min" };
                var reviews = Enumerable.Range(1, 3).Select(number => new Review
                {
                    Movie = movie,
                    Rating = number,
                    ReviewerName = $"Reviewer {number}",
                    Comment = $"Comment {number}",
                }).ToList();
                context.Reviews.AddRange(reviews);
                await context.SaveChangesAsync(cancellationToken);
                var reviewIds = await context.Reviews.OrderBy(review => review.Id)
                    .Select(review => review.Id)
                    .ToListAsync(cancellationToken);
                var totalPages = (reviewIds.Count + 1) / 2;

                var page = await client.GetFromJsonAsync<PagedResult<ReviewDto>>(
                    "/api/v2/reviews?page=2&pageSize=2", cancellationToken
                );
                Assert.NotNull(page);
                Assert.Equal(reviewIds.Count, page.TotalItems);
                Assert.Equal(2, page.CurrentPage);
                Assert.Equal(2, page.PageSize);
                Assert.Equal(totalPages, page.TotalPages);
                Assert.Equal(reviewIds.Skip(2).Take(2), page.Items.Select(review => review.Id));

                var lastPage = await client.GetFromJsonAsync<PagedResult<ReviewDto>>(
                    $"/api/v2/reviews?page={reviewIds.Count}&pageSize=1", cancellationToken
                );
                Assert.NotNull(lastPage);
                Assert.Equal(reviewIds.Count, lastPage.TotalItems);
                Assert.Equal(reviewIds.Count, lastPage.CurrentPage);
                Assert.Equal(reviewIds.Count, lastPage.TotalPages);
                Assert.Equal(1, lastPage.PageSize);
                var lastReview = Assert.Single(lastPage.Items);
                Assert.Equal(reviews[2].Id, lastReview.Id);
                Assert.Equal(reviews[2].Rating, lastReview.Rating);
                Assert.Equal(reviews[2].ReviewerName, lastReview.ReviewerName);
                Assert.Equal(reviews[2].Comment, lastReview.Comment);

                var emptyPage = await client.GetFromJsonAsync<PagedResult<ReviewDto>>(
                    "/api/v2/reviews?page=2147483647&pageSize=100", cancellationToken
                );
                Assert.NotNull(emptyPage);
                Assert.Empty(emptyPage.Items);
                Assert.Equal(reviewIds.Count, emptyPage.TotalItems);
                Assert.Equal(int.MaxValue, emptyPage.CurrentPage);
                Assert.Equal(100, emptyPage.PageSize);
                Assert.Equal((reviewIds.Count + 99) / 100, emptyPage.TotalPages);

                var defaults = await client.GetFromJsonAsync<PagedResult<ReviewDto>>(
                    "/api/v2/reviews", cancellationToken
                );
                Assert.NotNull(defaults);
                Assert.Equal(1, defaults.CurrentPage);
                Assert.Equal(10, defaults.PageSize);
                Assert.Equal(reviewIds.Take(10), defaults.Items.Select(review => review.Id));

                var limits = await client.GetFromJsonAsync<PagedResult<ReviewDto>>(
                    "/api/v2/reviews?page=0&pageSize=101", cancellationToken
                );
                Assert.NotNull(limits);
                Assert.Equal(1, limits.CurrentPage);
                Assert.Equal(100, limits.PageSize);
                Assert.Equal(reviewIds.Take(100), limits.Items.Select(review => review.Id));

                var v1Reviews = await client.GetFromJsonAsync<List<ReviewDto>>(
                    "/api/v1/reviews?page=2&pageSize=1", cancellationToken
                );
                Assert.NotNull(v1Reviews);
                Assert.Equal(reviewIds, v1Reviews.Select(review => review.Id).Order());

                await context.Reviews.ExecuteDeleteAsync(cancellationToken);
                var emptyResult = await client.GetFromJsonAsync<PagedResult<ReviewDto>>(
                    "/api/v2/reviews", cancellationToken
                );
                Assert.NotNull(emptyResult);
                Assert.Equal(0, emptyResult.TotalItems);
                Assert.Equal(0, emptyResult.TotalPages);
                Assert.Empty(emptyResult.Items);
            }
            finally
            {
                await TestDatabase.DeleteTestDatabaseAsync(connectionString);
            }
        }
    }
}
