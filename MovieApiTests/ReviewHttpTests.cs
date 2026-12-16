using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MovieCore.DTOs.Create;
using MovieCore.DTOs.Update;
using MovieCore.Models;
using MovieData;

namespace MovieApiTests;

public class ReviewHttpTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task ReviewErrors_ReturnProblemDetailsForMissingResourcesAndInvalidData(int version)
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
            var movie = new Movie { Title = "Review HTTP Movie", Year = "2020", Duration = "90" };
            var review = new Review
            {
                Movie = movie,
                Rating = 3,
                ReviewerName = "Original Reviewer",
                Comment = "Original comment",
            };
            context.Reviews.Add(review);
            await context.SaveChangesAsync(token);

            var reviewPath = $"/api/v{version}/reviews";
            using var missingMovieCreate = await client.PostAsJsonAsync(reviewPath, new ReviewCreateDto
            {
                MovieId = int.MaxValue,
                Rating = 5,
                ReviewerName = "Reviewer",
                Comment = "Review for missing movie",
            }, token);
            await AssertProblemDetailsAsync(
                missingMovieCreate,
                HttpStatusCode.NotFound,
                "Resource not found",
                $"Ingen film hittades med id {int.MaxValue}.",
                token
            );

            using var missingMovieUpdate = await client.PutAsJsonAsync($"{reviewPath}/{review.Id}", new ReviewUpdateDto
            {
                MovieId = int.MaxValue,
                Rating = 5,
                ReviewerName = "Changed Reviewer",
                Comment = "Changed comment",
            }, token);
            await AssertProblemDetailsAsync(
                missingMovieUpdate,
                HttpStatusCode.NotFound,
                "Resource not found",
                $"Ingen film hittades med id {int.MaxValue}.",
                token
            );

            using var missingReviewUpdate = await client.PutAsJsonAsync($"{reviewPath}/{int.MaxValue}", new ReviewUpdateDto
            {
                MovieId = movie.Id,
                Rating = 5,
                ReviewerName = "Changed Reviewer",
                Comment = "Changed comment",
            }, token);
            await AssertProblemDetailsAsync(
                missingReviewUpdate,
                HttpStatusCode.NotFound,
                "Resource not found",
                "Review not found.",
                token
            );

            using var missingReviewGet = await client.GetAsync($"{reviewPath}/{int.MaxValue}", token);
            await AssertProblemDetailsAsync(
                missingReviewGet,
                HttpStatusCode.NotFound,
                "Resource not found",
                "Review not found.",
                token
            );
            using var missingReviewDelete = await client.DeleteAsync($"{reviewPath}/{int.MaxValue}", token);
            await AssertProblemDetailsAsync(
                missingReviewDelete,
                HttpStatusCode.NotFound,
                "Resource not found",
                "Review not found.",
                token
            );

            using var invalidRating = await client.PostAsJsonAsync(reviewPath, new ReviewCreateDto
            {
                MovieId = movie.Id,
                Rating = 6,
                ReviewerName = "Reviewer",
                Comment = "Invalid rating",
            }, token);
            Assert.Equal(HttpStatusCode.BadRequest, invalidRating.StatusCode);
            Assert.Equal("application/problem+json", invalidRating.Content.Headers.ContentType?.MediaType);
            var validationProblem = await invalidRating.Content.ReadFromJsonAsync<ValidationProblemDetails>(token);
            Assert.NotNull(validationProblem);
            Assert.Equal((int)HttpStatusCode.BadRequest, validationProblem.Status);
            Assert.True(validationProblem.Errors.ContainsKey(nameof(ReviewCreateDto.Rating)));

            using var getReview = await client.GetAsync($"{reviewPath}/{review.Id}", token);
            Assert.Equal(HttpStatusCode.OK, getReview.StatusCode);
            var unchanged = await getReview.Content.ReadFromJsonAsync<MovieCore.DTOs.Read.ReviewDto>(token);
            Assert.NotNull(unchanged);
            Assert.Equal((3, "Original Reviewer", "Original comment"),
                (unchanged.Rating, unchanged.ReviewerName, unchanged.Comment));
        }
        finally
        {
            await TestDatabase.DeleteTestDatabaseAsync(connectionString);
        }
    }

    private static async Task AssertProblemDetailsAsync(
        HttpResponseMessage response,
        HttpStatusCode expectedStatus,
        string expectedTitle,
        string expectedDetail,
        CancellationToken token
    )
    {
        Assert.Equal(expectedStatus, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(token);
        Assert.NotNull(problem);
        Assert.Equal((int)expectedStatus, problem.Status);
        Assert.Equal(expectedTitle, problem.Title);
        Assert.Equal(expectedDetail, problem.Detail);
    }
}
