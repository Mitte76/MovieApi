using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MovieCore.DTOs.Create;
using MovieCore.DTOs.Query;
using MovieCore.DTOs.Read;
using MovieCore.Models;
using MovieData;

namespace MovieApiTests;

public class MovieReviewsHttpTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task PostMovieReview_UsesRouteMovieAndReturnsCreatedReview(int version)
    {
        var connectionString = TestDatabase.CreateConnectionString();
        var token = TestContext.Current.CancellationToken;

        try
        {
            await TestDatabase.CreateTestDatabaseAsync(connectionString);
            using var factory = TestApiFactory.CreateFactory(connectionString);
            using var client = factory.CreateClient();
            var options = new DbContextOptionsBuilder<MovieApiContext>()
                .UseSqlServer(connectionString)
                .Options;
            await using var context = new MovieApiContext(options);
            var routeMovie = new Movie
            {
                Title = "Movie review route target",
                Duration = "90",
                ReleaseDate = new DateOnly(2020, 1, 1),
            };
            var otherMovie = new Movie
            {
                Title = "Movie review body decoy",
                Duration = "90",
                ReleaseDate = new DateOnly(2020, 1, 1),
            };
            context.Movies.AddRange(routeMovie, otherMovie);
            await context.SaveChangesAsync(token);

            var response = await client.PostAsJsonAsync(
                $"/api/v{version}/movies/{routeMovie.Id}/reviews",
                new MovieReviewCreateDto
                {
                    Rating = 5,
                    ReviewerName = "Route Reviewer",
                    Comment = "Created for the route movie",
                },
                token
            );

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var created = await response.Content.ReadFromJsonAsync<ReviewDto>(token);
            Assert.NotNull(created);
            Assert.Equal((5, "Route Reviewer", "Created for the route movie"),
                (created.Rating, created.ReviewerName, created.Comment));
            Assert.NotNull(response.Headers.Location);
            Assert.EndsWith($"/api/v{version}/reviews/{created.Id}",
                response.Headers.Location.ToString(), StringComparison.OrdinalIgnoreCase);

            var savedReview = await context.Reviews.AsNoTracking()
                .SingleAsync(review => review.Id == created.Id, token);
            Assert.Equal(routeMovie.Id, savedReview.MovieId);
            Assert.NotEqual(otherMovie.Id, savedReview.MovieId);

            using var missingMovie = await client.PostAsJsonAsync(
                $"/api/v{version}/movies/{int.MaxValue}/reviews",
                new MovieReviewCreateDto
                {
                    Rating = 4,
                    ReviewerName = "Reviewer",
                    Comment = "Missing movie",
                },
                token
            );
            Assert.Equal(HttpStatusCode.NotFound, missingMovie.StatusCode);
            Assert.Equal("application/problem+json", missingMovie.Content.Headers.ContentType?.MediaType);
            var problem = await missingMovie.Content.ReadFromJsonAsync<ProblemDetails>(token);
            Assert.NotNull(problem);
            Assert.Equal((int)HttpStatusCode.NotFound, problem.Status);
            Assert.Equal($"Ingen film hittades med id {int.MaxValue}.", problem.Detail);
        }
        finally
        {
            await TestDatabase.DeleteTestDatabaseAsync(connectionString);
        }
    }

    [Fact]
    public async Task GetMovieReviews_FiltersByMovieAndPagesInVersion2()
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
            var movie = new Movie { Title = "Reviews for selected movie", Duration = "90", ReleaseDate = new DateOnly(2020, 1, 1) };
            var other = new Movie { Title = "Reviews for another movie", Duration = "90", ReleaseDate = new DateOnly(2020, 1, 1) };
            var empty = new Movie { Title = "Movie without reviews", Duration = "90", ReleaseDate = new DateOnly(2020, 1, 1) };
            var reviews = Enumerable.Range(1, 3).Select(i => new Review
            {
                Movie = movie, Rating = i, ReviewerName = $"Reviewer {i}", Comment = $"Comment {i}",
            }).ToArray();
            context.Movies.AddRange(movie, other, empty);
            context.Reviews.AddRange(reviews);
            context.Reviews.Add(new Review { Movie = other, Rating = 5, ReviewerName = "Other", Comment = "Other movie" });
            await context.SaveChangesAsync(token);

            var v1 = await client.GetFromJsonAsync<List<ReviewDto>>($"/api/v1/movies/{movie.Id}/reviews?page=2&pageSize=1", token);
            Assert.NotNull(v1);
            Assert.Equal(reviews.Select(review => review.Id).Order(), v1.Select(review => review.Id));
            Assert.Equal((reviews[0].Rating, reviews[0].ReviewerName, reviews[0].Comment),
                (v1[0].Rating, v1[0].ReviewerName, v1[0].Comment));

            var v2 = await client.GetFromJsonAsync<PagedResult<ReviewDto>>($"/api/v2/movies/{movie.Id}/reviews?page=2&pageSize=2", token);
            Assert.NotNull(v2);
            Assert.Equal((3, 2, 2, 2), (v2.TotalItems, v2.CurrentPage, v2.PageSize, v2.TotalPages));
            Assert.Equal(reviews.OrderBy(review => review.Id).Skip(2).Select(review => review.Id), v2.Items.Select(review => review.Id));
            var defaults = await client.GetFromJsonAsync<PagedResult<ReviewDto>>($"/api/v2/movies/{movie.Id}/reviews", token);
            Assert.Equal((1, 10, 3, 1), (defaults!.CurrentPage, defaults.PageSize, defaults.TotalItems, defaults.TotalPages));
            var outside = await client.GetFromJsonAsync<PagedResult<ReviewDto>>($"/api/v2/movies/{movie.Id}/reviews?page=2147483647&pageSize=101", token);
            Assert.Equal((int.MaxValue, 100, 3, 1), (outside!.CurrentPage, outside.PageSize, outside.TotalItems, outside.TotalPages));
            Assert.Empty(outside.Items);

            var emptyV1 = await client.GetFromJsonAsync<List<ReviewDto>>($"/api/v1/movies/{empty.Id}/reviews", token);
            Assert.Empty(emptyV1!);
            var emptyV2 = await client.GetFromJsonAsync<PagedResult<ReviewDto>>($"/api/v2/movies/{empty.Id}/reviews", token);
            Assert.Empty(emptyV2!.Items);
            Assert.Equal((0, 0), (emptyV2.TotalItems, emptyV2.TotalPages));
            foreach (var version in new[] { 1, 2 })
            {
                using var missing = await client.GetAsync($"/api/v{version}/movies/2147483647/reviews", token);
                Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
                var problem = await missing.Content.ReadFromJsonAsync<ProblemDetails>(token);
                Assert.Equal("Movie not found.", problem!.Detail);
            }
        }
        finally { await TestDatabase.DeleteTestDatabaseAsync(connectionString); }
    }
}
