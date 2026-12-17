using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MovieCore.DTOs.Create;
using MovieCore.DTOs.Read;
using MovieCore.DTOs.Update;
using MovieCore.Models;
using MovieData;

namespace MovieApiTests;

public class DocumentaryRulesTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task DocumentaryLimits_ApplyToCreateUpdateAndBothActorRoutes(int version)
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
            var documentary = await context.Set<Genre>().SingleAsync(g => g.GenreName == "Documentary", token);
            var actors = Enumerable.Range(1, 12).Select(i => new Actor { Name = $"Documentary Actor {i}", BirthYear = "1980" }).ToArray();
            context.Actors.AddRange(actors);
            await context.SaveChangesAsync(token);
            var ids = actors.Select(actor => actor.Id).ToArray();
            var path = $"/api/v{version}/movies";
            var create = new MovieCreateDto
            {
                Title = "Documentary test", ReleaseDate = new DateOnly(2020, 1, 1), Duration = "90",
                GenreIds = [documentary.Id], ActorIds = ids.Take(10).ToArray(),
                Details = new DetailsDto { BudgetMin = 500_000, BudgetMax = 1_000_000, Synopsis = "Story", Language = "English" },
            };
            using var created = await client.PostAsJsonAsync(path, create, token);
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
            var movie = await created.Content.ReadFromJsonAsync<MovieDto>(token);
            Assert.NotNull(movie);

            create.Title = "Unknown budget";
            create.Details.BudgetMin = null;
            create.Details.BudgetMax = null;
            create.ActorIds = ids.Take(10).Append(ids[0]).ToArray();
            using var unknownBudget = await client.PostAsJsonAsync(path, create, token);
            Assert.Equal(HttpStatusCode.Created, unknownBudget.StatusCode);
            create.Details.BudgetMin = 500_000;
            create.Details.BudgetMax = 1_000_000;

            create.Title = "Too many actors";
            create.ActorIds = ids.Take(11).ToArray();
            using var tooMany = await client.PostAsJsonAsync(path, create, token);
            await AssertValidationAsync(tooMany, "ActorIds", token);
            create.ActorIds = [];
            create.Details.BudgetMax = 1_000_001;
            using var tooExpensive = await client.PostAsJsonAsync(path, create, token);
            await AssertValidationAsync(tooExpensive, "Details.BudgetMax", token);

            var update = new UpdateMovieDto
            {
                Title = "Changed", ReleaseDate = create.ReleaseDate, Duration = "90", GenreIds = [documentary.Id],
                ActorIds = ids.Take(11).ToArray(),
                Details = new UpdateMovieDetailsDto { BudgetMin = 0, BudgetMax = 1_000_001, Synopsis = "Story", Language = "English" },
            };
            using var rejectedUpdate = await client.PutAsJsonAsync($"{path}/{movie.Id}", update, token);
            Assert.Equal(HttpStatusCode.BadRequest, rejectedUpdate.StatusCode);
            var errors = await rejectedUpdate.Content.ReadFromJsonAsync<ValidationProblemDetails>(token);
            Assert.NotNull(errors);
            Assert.True(errors.Errors.ContainsKey("ActorIds"));
            Assert.True(errors.Errors.ContainsKey("Details.BudgetMax"));
            foreach (var actor in ids.Skip(10))
            {
                using var response = actor == ids[10]
                    ? await client.PostAsJsonAsync($"{path}/{movie.Id}/actors", new MovieActorCreateDto { ActorId = actor, Role = "Lead" }, token)
                    : await client.PostAsync($"{path}/{movie.Id}/actors/{actor}", null, token);
                await AssertValidationAsync(response, "ActorId", token);
            }
            var stored = await context.Movies.AsNoTracking().Include(m => m.MovieActors).Include(m => m.Details).SingleAsync(m => m.Id == movie.Id, token);
            Assert.Equal("Documentary test", stored.Title);
            Assert.Equal(10, stored.MovieActors.Count);
            Assert.Equal(1_000_000, stored.Details!.BudgetMax);

            update.GenreIds = [];
            using var nonDocumentary = await client.PutAsJsonAsync($"{path}/{movie.Id}", update, token);
            Assert.Equal(HttpStatusCode.NoContent, nonDocumentary.StatusCode);
            update.GenreIds = [documentary.Id];
            using var changeGenre = await client.PutAsJsonAsync($"{path}/{movie.Id}", update, token);
            Assert.Equal(HttpStatusCode.BadRequest, changeGenre.StatusCode);
        }
        finally
        {
            await TestDatabase.DeleteTestDatabaseAsync(connectionString);
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task ConcurrentAdds_OnlyOneCanFillFinalSlot(int version)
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
            var genre = await context.Set<Genre>().SingleAsync(g => g.GenreName == "Documentary", token);
            var actors = Enumerable.Range(1, 13).Select(i => new Actor { Name = $"Concurrent actor {i}", BirthYear = "1980" }).ToArray();
            var movie = new Movie { Title = "Concurrent documentary", ReleaseDate = new DateOnly(2020, 1, 1), Duration = "90", Genres = [genre] };
            movie.MovieActors = actors.Take(9).Select(actor => new MovieActor { Actor = actor }).ToList();
            context.Movies.Add(movie);
            context.Actors.AddRange(actors.Skip(9));
            await context.SaveChangesAsync(token);

            var responses = await Task.WhenAll(actors.Skip(9).Select(actor => client.PostAsync($"/api/v{version}/movies/{movie.Id}/actors/{actor.Id}", null, token)));
            try
            {
                Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
                Assert.Equal(3, responses.Count(response => response.StatusCode == HttpStatusCode.BadRequest));
                Assert.Equal(10, await context.MovieActors.CountAsync(link => link.MovieId == movie.Id, token));
            }
            finally { foreach (var response in responses) response.Dispose(); }
        }
        finally { await TestDatabase.DeleteTestDatabaseAsync(connectionString); }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task RenameGenreToDocumentary_RejectsExistingNoncompliantMovies(int version)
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
            context.Remove(await context.Set<Genre>().SingleAsync(g => g.GenreName == "Documentary", token));
            var genre = new Genre { GenreName = "Custom genre" };
            context.Movies.Add(new Movie
            {
                Title = "Expensive", Duration = "90", ReleaseDate = new DateOnly(2020, 1, 1), Genres = [genre],
                Details = new MovieDetails { BudgetMin = 0, BudgetMax = 1_000_001, Synopsis = "Story", Language = "English" },
            });
            await context.SaveChangesAsync(token);
            using var response = await client.PutAsJsonAsync($"/api/v{version}/genres/{genre.Id}", new GenreCreateDto { GenreName = "Documentary" }, token);
            await AssertValidationAsync(response, "GenreName", token);
            Assert.Equal("Custom genre", await context.Set<Genre>().AsNoTracking().Where(g => g.Id == genre.Id).Select(g => g.GenreName).SingleAsync(token));
        }
        finally { await TestDatabase.DeleteTestDatabaseAsync(connectionString); }
    }

    private static async Task AssertValidationAsync(HttpResponseMessage response, string key, CancellationToken token)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(token);
        Assert.NotNull(problem);
        Assert.True(problem.Errors.Keys.Any(actual => string.Equals(actual, key, StringComparison.OrdinalIgnoreCase)),
            $"Expected {key}; actual errors: {string.Join(", ", problem.Errors.Keys)}");
    }
}
