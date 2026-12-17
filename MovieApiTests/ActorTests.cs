using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MovieCore.DTOs.Create;
using MovieCore.DTOs.Read;
using MovieCore.DTOs.Update;
using MovieCore.Models;
using MovieData;

namespace MovieApiTests
{
    public class ActorTests
    {
        [Fact]
        public async Task PutActor_UpdatesActor()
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

                var actor = new Actor { Name = "Testskådespelare", BirthYear = "1980" };

                context.Actors.Add(actor);
                await context.SaveChangesAsync(TestContext.Current.CancellationToken);

                var update = new ActorUpdateDto
                {
                    Name = "Uppdaterad skådespelare",
                    BirthYear = "1981",
                };

                var response = await client.PutAsJsonAsync(
                    $"/api/v1/actors/{actor.Id}",
                    update,
                    TestContext.Current.CancellationToken
                );

                Assert.Equal(System.Net.HttpStatusCode.NoContent, response.StatusCode);

                var savedActor = await client.GetFromJsonAsync<ActorDto>(
                    $"/api/v1/actors/{actor.Id}",
                    TestContext.Current.CancellationToken
                );

                Assert.NotNull(savedActor);
                Assert.Equal("Uppdaterad skådespelare", savedActor.Name);
                Assert.Equal("1981", savedActor.BirthYear);
            }
            finally
            {
                await TestDatabase.DeleteTestDatabaseAsync(connectionString);
            }
        }

        [Fact]
        public async Task PostActor_CreatesActor()
        {
            var connectionString = TestDatabase.CreateConnectionString();

            try
            {
                await TestDatabase.CreateTestDatabaseAsync(connectionString);
                using var factory = TestApiFactory.CreateFactory(connectionString);
                using var client = factory.CreateClient();

                var newActor = new ActorCreateDto { Name = "Ny skådespelare", BirthYear = "1990" };

                using var response = await client.PostAsJsonAsync(
                    "/api/v1/actors",
                    newActor,
                    TestContext.Current.CancellationToken
                );

                Assert.Equal(System.Net.HttpStatusCode.Created, response.StatusCode);

                var createdActor = await response.Content.ReadFromJsonAsync<ActorDto>(
                    TestContext.Current.CancellationToken
                );

                Assert.NotNull(createdActor);
                Assert.NotNull(response.Headers.Location);

                var savedActor = await client.GetFromJsonAsync<ActorDto>(
                    response.Headers.Location,
                    TestContext.Current.CancellationToken
                );

                Assert.NotNull(savedActor);
                Assert.Equal(createdActor.Id, savedActor.Id);
                Assert.Equal("Ny skådespelare", savedActor.Name);
                Assert.Equal("1990", savedActor.BirthYear);
            }
            finally
            {
                await TestDatabase.DeleteTestDatabaseAsync(connectionString);
            }
        }

        [Fact]
        public async Task DeleteActor_RemovesActor()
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

                var actor = new Actor { Name = "Skådespelare att ta bort", BirthYear = "1980" };

                context.Actors.Add(actor);
                await context.SaveChangesAsync(TestContext.Current.CancellationToken);

                using var deleteResponse = await client.DeleteAsync(
                    $"/api/v1/actors/{actor.Id}",
                    TestContext.Current.CancellationToken
                );

                Assert.Equal(System.Net.HttpStatusCode.NoContent, deleteResponse.StatusCode);

                using var getResponse = await client.GetAsync(
                    $"/api/v1/actors/{actor.Id}",
                    TestContext.Current.CancellationToken
                );

                Assert.Equal(System.Net.HttpStatusCode.NotFound, getResponse.StatusCode);
            }
            finally
            {
                await TestDatabase.DeleteTestDatabaseAsync(connectionString);
            }
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task GetActor_RespectsIncludeMovies(bool includeMovies)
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

                var actor = new Actor { Name = "Testskådespelare", BirthYear = "1980" };
                var movie = new Movie
                {
                    Title = "Testfilm",
                    ReleaseDate = new DateOnly(2020, 1, 1),
                    Duration = "90min",
                };

                context.MovieActors.Add(new MovieActor { Actor = actor, Movie = movie });
                await context.SaveChangesAsync(TestContext.Current.CancellationToken);

                var savedActor = await client.GetFromJsonAsync<JsonElement>(
                    $"/api/v1/actors/{actor.Id}?includeMovies={includeMovies.ToString().ToLowerInvariant()}",
                    TestContext.Current.CancellationToken
                );

                Assert.Equal("Testskådespelare", savedActor.GetProperty("name").GetString());

                if (includeMovies)
                {
                    var movies = savedActor.GetProperty("movies").EnumerateArray();
                    var savedMovie = Assert.Single(movies);

                    Assert.Equal(movie.Id, savedMovie.GetProperty("id").GetInt32());
                    Assert.Equal("Testfilm", savedMovie.GetProperty("title").GetString());
                }
                else
                {
                    Assert.False(savedActor.TryGetProperty("movies", out _));
                }
            }
            finally
            {
                await TestDatabase.DeleteTestDatabaseAsync(connectionString);
            }
        }

        private static async Task AssertProblemDetailsAsync(
            HttpResponseMessage response,
            CancellationToken token
        )
        {
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(token);
            Assert.NotNull(problem);
            Assert.Equal((int)HttpStatusCode.NotFound, problem.Status);
            Assert.Equal("Resource not found", problem.Title);
            Assert.Equal("Actor not found.", problem.Detail);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        public async Task MissingActorRequests_ReturnProblemDetails(int version)
        {
            var connectionString = TestDatabase.CreateConnectionString();
            var token = TestContext.Current.CancellationToken;
            var actorPath = $"/api/v{version}/actors/{int.MaxValue}";

            try
            {
                await TestDatabase.CreateTestDatabaseAsync(connectionString);
                using var factory = TestApiFactory.CreateFactory(connectionString);
                using var client = factory.CreateClient();

                using var getResponse = await client.GetAsync(actorPath, token);
                await AssertProblemDetailsAsync(getResponse, token);

                using var updateResponse = await client.PutAsJsonAsync(
                    actorPath,
                    new ActorUpdateDto { Name = "Missing actor", BirthYear = "2000" },
                    token
                );
                await AssertProblemDetailsAsync(updateResponse, token);

                using var deleteResponse = await client.DeleteAsync(actorPath, token);
                await AssertProblemDetailsAsync(deleteResponse, token);
            }
            finally
            {
                await TestDatabase.DeleteTestDatabaseAsync(connectionString);
            }
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task GetActors_RespectsIncludeMovies(bool includeMovies)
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

                var actor = new Actor { Name = "Testskådespelare", BirthYear = "1980" };
                var movie = new Movie
                {
                    Title = "Testfilm",
                    ReleaseDate = new DateOnly(2020, 1, 1),
                    Duration = "90min",
                };

                context.MovieActors.Add(new MovieActor { Actor = actor, Movie = movie });
                await context.SaveChangesAsync(TestContext.Current.CancellationToken);

                var actors = await client.GetFromJsonAsync<JsonElement>(
                    $"/api/v1/actors?includeMovies={includeMovies.ToString().ToLowerInvariant()}",
                    TestContext.Current.CancellationToken
                );

                var savedActor = actors
                    .EnumerateArray()
                    .Single(item => item.GetProperty("id").GetInt32() == actor.Id);

                Assert.Equal("Testskådespelare", savedActor.GetProperty("name").GetString());

                if (includeMovies)
                {
                    var movies = savedActor.GetProperty("movies").EnumerateArray();
                    var savedMovie = Assert.Single(movies);

                    Assert.Equal(movie.Id, savedMovie.GetProperty("id").GetInt32());
                    Assert.Equal("Testfilm", savedMovie.GetProperty("title").GetString());
                }
                else
                {
                    Assert.False(savedActor.TryGetProperty("movies", out _));
                }
            }
            finally
            {
                await TestDatabase.DeleteTestDatabaseAsync(connectionString);
            }
        }
    }
}
