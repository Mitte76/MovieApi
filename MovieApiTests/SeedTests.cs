using Microsoft.EntityFrameworkCore;
using MovieCore.Models;
using MovieData;

namespace MovieApiTests;

public class SeedTests
{
    [Fact]
    public async Task SeedAsync_AddsDocumentaryAndDoesNotDuplicateGenresWhenRepeated()
    {
        var connectionString = TestDatabase.CreateConnectionString();
        var token = TestContext.Current.CancellationToken;
        var options = new DbContextOptionsBuilder<MovieApiContext>()
            .UseSqlServer(connectionString).Options;

        try
        {
            await TestDatabase.CreateTestDatabaseAsync(connectionString);
            await using (var context = new MovieApiContext(options))
            {
                await DbSeeder.SeedAsync(context);
            }

            await using (var context = new MovieApiContext(options))
            {
                await DbSeeder.SeedAsync(context);
            }

            await using (var context = new MovieApiContext(options))
            {
                var genres = await context.Set<Genre>().AsNoTracking()
                    .Select(genre => genre.GenreName).ToListAsync(token);
                Assert.Equal(new[] { "Comedy", "Crime", "Documentary", "Satire", "Thriller" }, genres.OrderBy(name => name));
                Assert.Equal(3, await context.Movies.CountAsync(token));
                var movies = await context.Movies.AsNoTracking().ToDictionaryAsync(movie => movie.Title, token);
                Assert.Equal(new DateOnly(1992, 1, 21), movies["De hänsynslösa (Reservoir Dogs)"].ReleaseDate);
                Assert.Equal(new DateOnly(1979, 8, 17), movies["Monty Python's Life of Brian"].ReleaseDate);
                Assert.Equal(new DateOnly(2012, 12, 11), movies["Django Unchained"].ReleaseDate);
            }
        }
        finally
        {
            await TestDatabase.DeleteTestDatabaseAsync(connectionString);
        }
    }
}
