using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using MovieCore.DTOs.Read;
using MovieCore.DTOs.Update;
using MovieCore.Models;
using MovieData;

namespace MovieApiTests
{
    public class MovieTests
    {
        [Fact]
        public async Task PutMovie_UpdatesMovie()
        {
            var connectionString = TestDatabase.CreateConnectionString();

            try
            {
                await TestDatabase.CreateTestDatabaseAsync(connectionString);
                using var factory = TestApiFactory.CreateFactory(connectionString);
                using var client = factory.CreateClient();

                var options = new DbContextOptionsBuilder<MovieApiContext>()
                    .UseSqlServer(connectionString)
                    .Options;

                await using var context = new MovieApiContext(options);

                var movie = new Movie
                {
                    Title = "Testfilm",
                    ReleaseDate = new DateOnly(2020, 1, 1),
                    Duration = "90min",
                };

                context.Movies.Add(movie);
                await context.SaveChangesAsync(TestContext.Current.CancellationToken);

                var update = new UpdateMovieDto
                {
                    Title = "Uppdaterad testfilm",
                    ReleaseDate = new DateOnly(2021, 1, 1),
                    Duration = "100min",
                };

                var response = await client.PutAsJsonAsync(
                    $"/api/v1/movies/{movie.Id}",
                    update,
                    TestContext.Current.CancellationToken
                );

                Assert.Equal(System.Net.HttpStatusCode.NoContent, response.StatusCode);

                var savedMovie = await client.GetFromJsonAsync<MovieDetailedDto>(
                    $"/api/v1/movies/{movie.Id}",
                    TestContext.Current.CancellationToken
                );

                Assert.NotNull(savedMovie);
                Assert.Equal("Uppdaterad testfilm", savedMovie.Title);
                Assert.Equal(new DateOnly(2021, 1, 1), savedMovie.ReleaseDate);
                Assert.Equal("100min", savedMovie.Duration);
            }
            finally
            {
                await TestDatabase.DeleteTestDatabaseAsync(connectionString);
            }
        }
    }
}
