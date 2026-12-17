using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MovieCore.DTOs.Read;
using MovieCore.Models;
using MovieData;

namespace MovieApiTests;

public class MoviePatchHttpTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task Patch_UpdatesMovieAndDetailsAndRejectsInvalidChanges(int version)
    {
        var connectionString = TestDatabase.CreateConnectionString();
        var token = TestContext.Current.CancellationToken;
        try
        {
            await TestDatabase.CreateTestDatabaseAsync(connectionString);
            var options = new DbContextOptionsBuilder<MovieApiContext>().UseSqlServer(connectionString).Options;
            await using var context = new MovieApiContext(options);
            var genre = new Genre { GenreName = "Documentary" };
            var actor = new Actor { Name = "Patch Actor", BirthYear = "1980" };
            var movie = new Movie
            {
                Title = "Patch original", Duration = "90", ReleaseDate = new DateOnly(2020, 1, 1),
                Genres = [genre], MovieActors = [new MovieActor { Actor = actor, Role = "Lead" }],
                Details = new MovieDetails { Synopsis = "Original synopsis", Language = "Swedish", BudgetMin = 100, BudgetMax = 200 },
            };
            var other = new Movie { Title = "Other title", Duration = "80", ReleaseDate = new DateOnly(2020, 1, 1) };
            var noDetails = new Movie { Title = "No details", Duration = "80", ReleaseDate = new DateOnly(2020, 1, 1) };
            context.Movies.AddRange(movie, other, noDetails);
            await context.SaveChangesAsync(token);

            using var factory = TestApiFactory.CreateFactory(connectionString);
            using var client = factory.CreateClient();
            var path = $"/api/v{version}/movies/{movie.Id}";
            using var updated = await Patch(client, path, """
                [{"op":"replace","path":"/title","value":"Changed title"},
                 {"op":"replace","path":"/details/language","value":"English"}]
                """, token);
            Assert.Equal(HttpStatusCode.NoContent, updated.StatusCode);
            var saved = await client.GetFromJsonAsync<MovieDetailedDto>($"{path}/details", token);
            Assert.NotNull(saved);
            Assert.Equal("Changed title", saved.Title);
            Assert.Equal("English", saved.Details!.Language);
            Assert.Equal("Original synopsis", saved.Details.Synopsis);
            Assert.Equal(genre.Id, Assert.Single(saved.Genres!).Id);
            Assert.Equal(actor.Id, Assert.Single(saved.Actors!).Id);
            Assert.Equal("Lead", Assert.Single(saved.MovieActors!).Role);

            using var invalidPath = await Patch(client, path, """
                [{"op":"replace","path":"/title","value":"Not saved"},
                 {"op":"replace","path":"/doesNotExist","value":"x"}]
                """, token);
            Assert.Equal(HttpStatusCode.BadRequest, invalidPath.StatusCode);
            Assert.NotNull(await invalidPath.Content.ReadFromJsonAsync<ValidationProblemDetails>(token));
            using var invalidBudget = await Patch(client, path, """
                [{"op":"replace","path":"/details/budgetMax","value":1000001}]
                """, token);
            Assert.Equal(HttpStatusCode.BadRequest, invalidBudget.StatusCode);
            using var duplicate = await Patch(client, path, """
                [{"op":"replace","path":"/title","value":"other TITLE"}]
                """, token);
            Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);
            using var invalidTitle = await Patch(client, path, """
                [{"op":"replace","path":"/title","value":""}]
                """, token);
            Assert.Equal(HttpStatusCode.BadRequest, invalidTitle.StatusCode);
            foreach (var invalid in new[]
            {
                "[{\"op\":\"unknown\",\"path\":\"/title\",\"value\":\"x\"}]",
                "[{\"op\":\"replace\",\"value\":\"x\"}]",
                "[{\"op\":\"replace\",\"path\":\"/details/budgetMin\"}]",
                "[{\"op\":\"replace\",\"path\":\"/details\"}]",
                "[null]",
                "[{\"op\":\"copy\",\"path\":\"/title\"}]",
                "[{\"op\":\"replace\",\"path\":\"/releaseDate\",\"value\":\"not-a-date\"}]",
                "[{\"op\":\"replace\",\"path\":\"/details/language\",\"value\":{}}]",
                "[{\"op\":\"test\",\"path\":\"/title\",\"value\":\"wrong\"}]",
            })
            {
                using var badOperation = await Patch(client, path, invalid, token);
                Assert.Equal(HttpStatusCode.BadRequest, badOperation.StatusCode);
            }
            saved = await client.GetFromJsonAsync<MovieDetailedDto>($"{path}/details", token);
            Assert.Equal("Changed title", saved!.Title);
            Assert.Equal(200, saved.Details!.BudgetMax);

            var missingPath = $"/api/v{version}/movies/{noDetails.Id}";
            using var missing = await Patch(client, missingPath, """
                [{"op":"replace","path":"/details/language","value":"English"}]
                """, token);
            Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
            var problem = await missing.Content.ReadFromJsonAsync<ValidationProblemDetails>(token);
            Assert.NotNull(problem);
            Assert.Contains(problem.Errors["details"], message => message.Contains("no details"));
            using var incomplete = await Patch(client, missingPath, """
                [{"op":"add","path":"/details","value":{"language":"English"}}]
                """, token);
            Assert.Equal(HttpStatusCode.BadRequest, incomplete.StatusCode);
            using var createDetails = await Patch(client, missingPath, """
                [{"op":"add","path":"/details","value":{"synopsis":"A synopsis","language":"English","budgetMin":null,"budgetMax":null}}]
                """, token);
            Assert.Equal(HttpStatusCode.NoContent, createDetails.StatusCode);
            var createdDetails = await client.GetFromJsonAsync<MovieDetailedDto>($"{missingPath}/details", token);
            Assert.Equal("A synopsis", createdDetails!.Details!.Synopsis);
            using var range = await Patch(client, missingPath, """
                [{"op":"replace","path":"/details/budgetMin","value":100},
                 {"op":"replace","path":"/details/budgetMax","value":200}]
                """, token);
            Assert.Equal(HttpStatusCode.NoContent, range.StatusCode);
            createdDetails = await client.GetFromJsonAsync<MovieDetailedDto>($"{missingPath}/details", token);
            Assert.Equal((100L, 200L), (createdDetails!.Details!.BudgetMin, createdDetails.Details.BudgetMax));
            using var unknownBudget = await Patch(client, missingPath, """
                [{"op":"replace","path":"/details/budgetMin","value":null},
                 {"op":"replace","path":"/details/budgetMax","value":null}]
                """, token);
            Assert.Equal(HttpStatusCode.NoContent, unknownBudget.StatusCode);
            createdDetails = await client.GetFromJsonAsync<MovieDetailedDto>($"{missingPath}/details", token);
            Assert.Null(createdDetails!.Details!.BudgetMin);
            Assert.Null(createdDetails.Details.BudgetMax);
            using var remove = await Patch(client, missingPath, """
                [{"op":"remove","path":"/details"}]
                """, token);
            Assert.Equal(HttpStatusCode.NoContent, remove.StatusCode);
            createdDetails = await client.GetFromJsonAsync<MovieDetailedDto>($"{missingPath}/details", token);
            Assert.Null(createdDetails!.Details);
            using var sequential = await Patch(client, missingPath, """
                [{"op":"add","path":"/details","value":{"synopsis":"Synopsis","language":"Swedish"}},
                 {"op":"replace","path":"/details/language","value":"English"}]
                """, token);
            Assert.Equal(HttpStatusCode.NoContent, sequential.StatusCode);
            createdDetails = await client.GetFromJsonAsync<MovieDetailedDto>($"{missingPath}/details", token);
            Assert.Equal("English", createdDetails!.Details!.Language);
            using var operations = await Patch(client, missingPath, """
                [{"op":"test","path":"/title","value":"No details"},
                 {"op":"copy","from":"/details/language","path":"/details/synopsis"},
                 {"op":"move","from":"/details/synopsis","path":"/details/language"},
                 {"op":"replace","path":"/details/synopsis","value":"Restored"}]
                """, token);
            Assert.Equal(HttpStatusCode.NoContent, operations.StatusCode);
            createdDetails = await client.GetFromJsonAsync<MovieDetailedDto>($"{missingPath}/details", token);
            Assert.Equal(("English", "Restored"), (createdDetails!.Details!.Language, createdDetails.Details.Synopsis));
            var tooMany = "[" + string.Join(",", Enumerable.Repeat("{\"op\":\"test\",\"path\":\"/title\",\"value\":\"Changed title\"}", 33)) + "]";
            using var limit = await Patch(client, path, tooMany, token);
            Assert.Equal(HttpStatusCode.BadRequest, limit.StatusCode);

            using var absent = await Patch(client, $"/api/v{version}/movies/2147483647", "[]", token);
            Assert.Equal(HttpStatusCode.NotFound, absent.StatusCode);
            using var malformed = await Patch(client, path, "not json", token);
            Assert.Equal(HttpStatusCode.BadRequest, malformed.StatusCode);
        }
        finally { await TestDatabase.DeleteTestDatabaseAsync(connectionString); }
    }

    private static async Task<HttpResponseMessage> Patch(HttpClient client, string path, string json, CancellationToken token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Patch, path)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json-patch+json"),
        };
        return await client.SendAsync(request, token);
    }
}
