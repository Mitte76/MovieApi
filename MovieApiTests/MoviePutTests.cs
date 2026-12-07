using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using MovieApi;
using MovieCore.DTOs.Read;
using MovieCore.DTOs.Update;
using MovieCore.Models;
using MovieData;

namespace MovieApiTests
{
    public class MoviePutTests
    {
        private WebApplicationFactory<Program> CreateFactory(string connectionString)
        {
            return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration(
                    (context, config) =>
                    {
                        config.AddInMemoryCollection(
                            new Dictionary<string, string?>
                            {
                                ["ConnectionStrings:DefaultConnection"] = connectionString,
                            }
                        );
                    }
                );
            });
        }

        private async Task CreateTestDatabaseAsync(string connectionString)
        {
            var options = new DbContextOptionsBuilder<MovieApiContext>()
                .UseSqlServer(connectionString)
                .Options;

            await using var context = new MovieApiContext(options);
            await context.Database.MigrateAsync();
        }

        private async Task DeleteTestDatabaseAsync(string connectionString)
        {
            var options = new DbContextOptionsBuilder<MovieApiContext>()
                .UseSqlServer(connectionString)
                .Options;

            await using var context = new MovieApiContext(options);
            await context.Database.EnsureDeletedAsync();
        }

        [Fact]
        public async Task PutMovie_UpdatesMovie()
        {
            var databaseName = $"MovieApiTest_{Guid.NewGuid():N}";
            var connectionString =
                $"Server=(localdb)\\MSSQLLocalDB;Database={databaseName};Trusted_Connection=True;TrustServerCertificate=True;";

            try
            {
                await CreateTestDatabaseAsync(connectionString);

                using var factory = CreateFactory(connectionString);
                using var client = factory.CreateClient();

                var options = new DbContextOptionsBuilder<MovieApiContext>()
                    .UseSqlServer(connectionString)
                    .Options;

                await using var context = new MovieApiContext(options);

                var movie = new Movie
                {
                    Title = "Testfilm",
                    Year = "2020",
                    Duration = "90min",
                };

                context.Movies.Add(movie);
                await context.SaveChangesAsync();

                var update = new UpdateMovieDto
                {
                    Title = "Uppdaterad testfilm",
                    Year = "2021",
                    Duration = "100min",
                };

                var response = await client.PutAsJsonAsync($"/api/v1/movies/{movie.Id}", update);

                Assert.Equal(System.Net.HttpStatusCode.NoContent, response.StatusCode);

                var savedMovie = await client.GetFromJsonAsync<MovieDetailedDto>(
                    $"/api/v1/movies/{movie.Id}"
                );

                Assert.NotNull(savedMovie);
                Assert.Equal("Uppdaterad testfilm", savedMovie.Title);
                Assert.Equal("2021", savedMovie.Year);
                Assert.Equal("100min", savedMovie.Duration);
            }
            finally
            {
                await DeleteTestDatabaseAsync(connectionString);
            }
        }
    }
}
