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

public class BudgetRangeTests
{
    private const string PreviousMigration = "20261217094001_ReplaceMovieYearWithReleaseDate";
    private const string BudgetMigration = "20261217105623_ReplaceBudgetWithRange";

    [Theory]
    [InlineData(null, null, true)]
    [InlineData(0L, 0L, true)]
    [InlineData(100000000L, 200000000L, true)]
    [InlineData(long.MaxValue, long.MaxValue, true)]
    [InlineData(-1L, 0L, false)]
    [InlineData(0L, -1L, false)]
    [InlineData(10L, 9L, false)]
    [InlineData(10L, null, false)]
    [InlineData(null, 10L, false)]
    public void Validate_ChecksBothLimits(long? min, long? max, bool valid)
    {
        Assert.Equal(valid, BudgetRange.Validate(min, max) is null);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task MovieEndpoints_ValidateAndRoundTripBudget(int version)
    {
        var connectionString = TestDatabase.CreateConnectionString();
        var token = TestContext.Current.CancellationToken;
        try
        {
            await TestDatabase.CreateTestDatabaseAsync(connectionString);
            using var factory = TestApiFactory.CreateFactory(connectionString);
            using var client = factory.CreateClient();
            var path = $"/api/v{version}/movies";
            var dto = new MovieCreateDto
            {
                Title = "Budget test", ReleaseDate = new DateOnly(2020, 1, 1), Duration = "90",
                Details = new DetailsDto { BudgetMin = 100_000_000, BudgetMax = 200_000_000, Synopsis = "Story", Language = "English" },
            };
            using var created = await client.PostAsJsonAsync(path, dto, token);
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
            var movie = await created.Content.ReadFromJsonAsync<MovieDto>(token);
            Assert.NotNull(movie);
            var detail = await client.GetFromJsonAsync<MovieDetailedDto>($"{path}/{movie.Id}/details", token);
            Assert.NotNull(detail?.Details);
            Assert.Equal((100_000_000L, 200_000_000L), (detail.Details.BudgetMin, detail.Details.BudgetMax));

            foreach (var (min, max) in new (long?, long?)[] { (-1, 1), (10, 9), (10, null), (null, 10) })
            {
                dto.Details.BudgetMin = min;
                dto.Details.BudgetMax = max;
                using var badCreate = await client.PostAsJsonAsync(path, dto, token);
                Assert.Equal(HttpStatusCode.BadRequest, badCreate.StatusCode);
                var problem = await badCreate.Content.ReadFromJsonAsync<ValidationProblemDetails>(token);
                Assert.NotNull(problem);
                Assert.True(problem.Errors.ContainsKey("Details"));
                using var badUpdate = await client.PutAsJsonAsync($"{path}/{movie.Id}", new UpdateMovieDto
                {
                    Title = dto.Title, ReleaseDate = dto.ReleaseDate, Duration = dto.Duration,
                    Details = new UpdateMovieDetailsDto { BudgetMin = min, BudgetMax = max, Synopsis = "Story", Language = "English" },
                }, token);
                Assert.Equal(HttpStatusCode.BadRequest, badUpdate.StatusCode);
            }

            var unchanged = await client.GetFromJsonAsync<MovieDetailedDto>($"{path}/{movie.Id}/details", token);
            Assert.Equal((100_000_000L, 200_000_000L), (unchanged!.Details!.BudgetMin, unchanged.Details.BudgetMax));
            using var unknown = await client.PutAsJsonAsync($"{path}/{movie.Id}", new UpdateMovieDto
            {
                Title = dto.Title, ReleaseDate = dto.ReleaseDate, Duration = dto.Duration,
                Details = new UpdateMovieDetailsDto { Synopsis = "Story", Language = "English" },
            }, token);
            Assert.Equal(HttpStatusCode.NoContent, unknown.StatusCode);
            var unknownResult = await client.GetFromJsonAsync<MovieDetailedDto>($"{path}/{movie.Id}/details", token);
            Assert.Null(unknownResult!.Details!.BudgetMin);
            Assert.Null(unknownResult.Details.BudgetMax);

            using var exact = await client.PutAsJsonAsync($"{path}/{movie.Id}", new UpdateMovieDto
            {
                Title = dto.Title, ReleaseDate = dto.ReleaseDate, Duration = dto.Duration,
                Details = new UpdateMovieDetailsDto { BudgetMin = long.MaxValue, BudgetMax = long.MaxValue, Synopsis = "Story", Language = "English" },
            }, token);
            Assert.Equal(HttpStatusCode.NoContent, exact.StatusCode);
            var exactResult = await client.GetFromJsonAsync<MovieDetailedDto>($"{path}/{movie.Id}/details", token);
            Assert.Equal((long.MaxValue, long.MaxValue), (exactResult!.Details!.BudgetMin, exactResult.Details.BudgetMax));

            using var legacy = await client.PostAsJsonAsync(path, new
            {
                title = "Legacy", releaseDate = "2020-01-01", duration = "90",
                details = new { budget = "100", synopsis = "Story", language = "English" },
            }, token);
            Assert.Equal(HttpStatusCode.BadRequest, legacy.StatusCode);
        }
        finally
        {
            await TestDatabase.DeleteTestDatabaseAsync(connectionString);
        }
    }

    [Fact]
    public async Task Migration_ConvertsKnownAndNumericBudgetsAndRejectsUnsupportedText()
    {
        var connectionString = TestDatabase.CreateConnectionString();
        var token = TestContext.Current.CancellationToken;
        var options = new DbContextOptionsBuilder<MovieApiContext>().UseSqlServer(connectionString).Options;
        try
        {
            await using var context = new MovieApiContext(options);
            var migrator = context.GetService<IMigrator>();
            await migrator.MigrateAsync(PreviousMigration, token);
            await context.Database.ExecuteSqlRawAsync("""
                INSERT INTO [Movies] ([Title], [ReleaseDate], [Duration]) VALUES ('A','2020-01-01','90'),('B','2020-01-01','90'),('C','2020-01-01','90'),('D','2020-01-01','90');
                INSERT INTO [MovieDetails] ([MovieId], [Budget], [Synopsis], [Language])
                SELECT [Id], CASE [Title] WHEN 'A' THEN N'$1.2–3 million' WHEN 'B' THEN '$4 million' WHEN 'C' THEN '123' ELSE 'unknown' END, 'Story', 'English' FROM [Movies];
                """, token);
            var error = await Assert.ThrowsAsync<SqlException>(() => migrator.MigrateAsync(BudgetMigration, token));
            Assert.Contains("Unrecognized budget text", error.Message);
            Assert.DoesNotContain(BudgetMigration, await context.Database.GetAppliedMigrationsAsync(token));
            Assert.Equal("unknown", await context.Database.SqlQueryRaw<string>("SELECT [Budget] AS [Value] FROM [MovieDetails] WHERE [Budget] = 'unknown'").SingleAsync(token));

            await context.Database.ExecuteSqlRawAsync("UPDATE [MovieDetails] SET [Budget] = '' WHERE [Budget] = 'unknown'", token);
            await migrator.MigrateAsync(BudgetMigration, token);
            var details = await context.Movies.AsNoTracking()
                .Select(movie => new { movie.Id, movie.Title, movie.Details })
                .ToDictionaryAsync(movie => movie.Title, token);
            Assert.Equal((1_200_000L, 3_000_000L), (details["A"].Details!.BudgetMin, details["A"].Details!.BudgetMax));
            Assert.Equal((4_000_000L, 4_000_000L), (details["B"].Details!.BudgetMin, details["B"].Details!.BudgetMax));
            Assert.Equal((123L, 123L), (details["C"].Details!.BudgetMin, details["C"].Details!.BudgetMax));
            Assert.Null(details["D"].Details!.BudgetMin);
            Assert.Null(details["D"].Details!.BudgetMax);
            var constraintError = await Assert.ThrowsAsync<SqlException>(() => context.Database.ExecuteSqlRawAsync(
                "UPDATE [MovieDetails] SET [BudgetMin] = -1, [BudgetMax] = 10 WHERE [MovieId] = {0}",
                new object[] { details["A"].Id }, token));
            Assert.Contains("CK_MovieDetails_BudgetRange", constraintError.Message);
            var rollback = await Assert.ThrowsAsync<SqlException>(() => migrator.MigrateAsync(PreviousMigration, token));
            Assert.Contains("Rolling back would discard budget ranges", rollback.Message);
            Assert.Contains(BudgetMigration, await context.Database.GetAppliedMigrationsAsync(token));
        }
        finally
        {
            await TestDatabase.DeleteTestDatabaseAsync(connectionString);
        }
    }
}
