using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MovieCore.DTOs.Create;
using MovieCore.DTOs.Read;
using MovieCore.DTOs.Update;
using MovieCore.Models;
using MovieData;

namespace MovieApiTests;

public class MovieTitleUniquenessTests
{
    private const string PreviousMigration = "20261217105623_ReplaceBudgetWithRange";
    private const string TitleMigration = "20261217111947_MakeMovieTitleUnique";

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task Movies_RejectDuplicateTitlesButAllowOwnTitle(int version)
    {
        var connectionString = TestDatabase.CreateConnectionString();
        var token = TestContext.Current.CancellationToken;
        try
        {
            await TestDatabase.CreateTestDatabaseAsync(connectionString);
            using var factory = TestApiFactory.CreateFactory(connectionString);
            using var client = factory.CreateClient();
            var path = $"/api/v{version}/movies";
            using var created = await client.PostAsJsonAsync(path, Create("Matrix"), token);
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
            var movie = await created.Content.ReadFromJsonAsync<MovieDto>(token);
            Assert.NotNull(movie);
            using var duplicate = await client.PostAsJsonAsync(path, Create("  mAtRiX  "), token);
            await AssertTitleErrorAsync(duplicate, token);

            using var second = await client.PostAsJsonAsync(path, Create("Another film"), token);
            Assert.Equal(HttpStatusCode.Created, second.StatusCode);
            var other = await second.Content.ReadFromJsonAsync<MovieDto>(token);
            Assert.NotNull(other);
            using var rejected = await client.PutAsJsonAsync($"{path}/{other.Id}", Update(" MATRIX "), token);
            await AssertTitleErrorAsync(rejected, token);
            using var unchanged = await client.GetAsync($"{path}/{other.Id}", token);
            var saved = await unchanged.Content.ReadFromJsonAsync<MovieDetailedDto>(token);
            Assert.Equal("Another film", saved!.Title);
            using var allowed = await client.PutAsJsonAsync($"{path}/{movie.Id}", Update("matrix"), token);
            Assert.Equal(HttpStatusCode.NoContent, allowed.StatusCode);
        }
        finally { await TestDatabase.DeleteTestDatabaseAsync(connectionString); }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task ConcurrentCreates_AllowOnlyOneMatchingTitle(int version)
    {
        var connectionString = TestDatabase.CreateConnectionString();
        var token = TestContext.Current.CancellationToken;
        try
        {
            await TestDatabase.CreateTestDatabaseAsync(connectionString);
            using var factory = TestApiFactory.CreateFactory(connectionString);
            using var client = factory.CreateClient();
            var responses = await Task.WhenAll(Enumerable.Range(0, 8).Select(i =>
                client.PostAsJsonAsync($"/api/v{version}/movies", Create(i % 2 == 0 ? "Shared title" : " shared TITLE "), token)));
            try
            {
                Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
                Assert.Equal(7, responses.Count(response => response.StatusCode == HttpStatusCode.BadRequest));
                var options = new DbContextOptionsBuilder<MovieApiContext>().UseSqlServer(connectionString).Options;
                await using var context = new MovieApiContext(options);
                Assert.Equal(1, await context.Movies.CountAsync(movie => EF.Property<string>(movie, "NormalizedTitle") == "Shared title", token));
            }
            finally { foreach (var response in responses) response.Dispose(); }
        }
        finally { await TestDatabase.DeleteTestDatabaseAsync(connectionString); }
    }

    [Fact]
    public async Task Database_UniqueIndexRejectsDirectDuplicateWrites()
    {
        var connectionString = TestDatabase.CreateConnectionString();
        var token = TestContext.Current.CancellationToken;
        try
        {
            await TestDatabase.CreateTestDatabaseAsync(connectionString);
            var options = new DbContextOptionsBuilder<MovieApiContext>().UseSqlServer(connectionString).Options;
            await using var context = new MovieApiContext(options);
            context.Movies.Add(new Movie { Title = "Database title", ReleaseDate = new DateOnly(2020, 1, 1), Duration = "90" });
            await context.SaveChangesAsync(token);
            context.Movies.Add(new Movie { Title = " database TITLE ", ReleaseDate = new DateOnly(2021, 1, 1), Duration = "90" });
            var exception = await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync(token));
            Assert.Contains("IX_Movies_NormalizedTitle", exception.InnerException!.Message);
        }
        finally { await TestDatabase.DeleteTestDatabaseAsync(connectionString); }
    }

    [Fact]
    public async Task Migration_DuplicateTitlesFailWithoutChangingExistingData()
    {
        var connectionString = TestDatabase.CreateConnectionString();
        var token = TestContext.Current.CancellationToken;
        try
        {
            var options = new DbContextOptionsBuilder<MovieApiContext>().UseSqlServer(connectionString).Options;
            await using var context = new MovieApiContext(options);
            var migrator = context.GetService<IMigrator>();
            await migrator.MigrateAsync(PreviousMigration, token);
            await context.Database.ExecuteSqlRawAsync("INSERT INTO [Movies] ([Title], [ReleaseDate], [Duration]) VALUES ('Matrix','2020-01-01','90'),(' matrix ','2021-01-01','90')", token);
            var error = await Assert.ThrowsAsync<SqlException>(() => migrator.MigrateAsync(TitleMigration, token));
            Assert.Contains("Duplicate movie titles", error.Message);
            Assert.DoesNotContain(TitleMigration, await context.Database.GetAppliedMigrationsAsync(token));
            var count = await context.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM [Movies]").SingleAsync(token);
            Assert.Equal(2, count);
        }
        finally { await TestDatabase.DeleteTestDatabaseAsync(connectionString); }
    }

    private static MovieCreateDto Create(string title) => new()
    {
        Title = title, ReleaseDate = new DateOnly(2020, 1, 1), Duration = "90",
    };

    private static UpdateMovieDto Update(string title) => new()
    {
        Title = title, ReleaseDate = new DateOnly(2020, 1, 1), Duration = "90",
    };

    private static async Task AssertTitleErrorAsync(HttpResponseMessage response, CancellationToken token)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(token);
        Assert.NotNull(problem);
        Assert.True(problem.Errors.ContainsKey("Title"));
    }
}
