using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MovieCore.Models;
using MovieData;

namespace MovieApiTests;

public class ReleaseDateMigrationTests
{
    private const string PreviousMigration = "20261207222227_MakeGenreNameUnique";
    private const string ReleaseDateMigration = "20261217094001_ReplaceMovieYearWithReleaseDate";

    [Fact]
    public async Task Upgrade_WithExistingMoviesFailsWithoutDiscardingTheirYears()
    {
        var connectionString = TestDatabase.CreateConnectionString();
        var options = new DbContextOptionsBuilder<MovieApiContext>().UseSqlServer(connectionString).Options;
        var token = TestContext.Current.CancellationToken;

        try
        {
            await using var context = new MovieApiContext(options);
            var migrator = context.GetService<IMigrator>();
            await migrator.MigrateAsync(PreviousMigration, token);
            await context.Database.ExecuteSqlRawAsync(
                "INSERT INTO [Movies] ([Title], [Year], [Duration]) VALUES ('Existing movie', '2020', '90')", token
            );

            var error = await Assert.ThrowsAsync<SqlException>(() => migrator.MigrateAsync(ReleaseDateMigration, token));
            Assert.Contains("Existing movies require explicit release dates", error.Message);
            Assert.DoesNotContain(ReleaseDateMigration, await context.Database.GetAppliedMigrationsAsync(token));
            var year = await context.Database.SqlQueryRaw<string>("SELECT [Year] AS [Value] FROM [Movies] WHERE [Title] = 'Existing movie'").SingleAsync(token);
            Assert.Equal("2020", year);
        }
        finally
        {
            await TestDatabase.DeleteTestDatabaseAsync(connectionString);
        }
    }

    [Fact]
    public async Task Downgrade_WithExistingMoviesFailsWithoutDiscardingTheirDates()
    {
        var connectionString = TestDatabase.CreateConnectionString();
        var options = new DbContextOptionsBuilder<MovieApiContext>().UseSqlServer(connectionString).Options;
        var token = TestContext.Current.CancellationToken;

        try
        {
            await TestDatabase.CreateTestDatabaseAsync(connectionString);
            await using var context = new MovieApiContext(options);
            context.Movies.Add(new Movie { Title = "Existing movie", ReleaseDate = new DateOnly(2020, 7, 12), Duration = "90" });
            await context.SaveChangesAsync(token);

            var migrator = context.GetService<IMigrator>();
            var error = await Assert.ThrowsAsync<SqlException>(() => migrator.MigrateAsync(PreviousMigration, token));
            Assert.Contains("Rolling back this migration would discard movie release dates", error.Message);
            Assert.Contains(ReleaseDateMigration, await context.Database.GetAppliedMigrationsAsync(token));
            Assert.Equal(new DateOnly(2020, 7, 12), await context.Movies.AsNoTracking().Select(movie => movie.ReleaseDate).SingleAsync(token));
        }
        finally
        {
            await TestDatabase.DeleteTestDatabaseAsync(connectionString);
        }
    }
}
