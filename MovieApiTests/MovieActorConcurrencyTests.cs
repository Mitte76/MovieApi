using System.Net;
using Microsoft.EntityFrameworkCore;
using MovieCore.Models;
using MovieData;

namespace MovieApiTests;

public class MovieActorConcurrencyTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task ParallelAddsOfSameActor_CreateOnlyOneAssociation(int version)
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
            var movie = new Movie { Title = "Concurrent association", ReleaseDate = new DateOnly(2020, 1, 1), Duration = "90" };
            var actor = new Actor { Name = "Concurrent actor", BirthYear = "1980" };
            context.Movies.Add(movie);
            context.Actors.Add(actor);
            await context.SaveChangesAsync(token);

            var requests = Enumerable.Range(0, 8).Select(_ =>
                client.PostAsync($"/api/v{version}/movies/{movie.Id}/actors/{actor.Id}", null, token));
            var responses = await Task.WhenAll(requests);
            try
            {
                Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
                Assert.Equal(7, responses.Count(response => response.StatusCode == HttpStatusCode.Conflict));
                Assert.Equal(1, await context.MovieActors.CountAsync(
                    link => link.MovieId == movie.Id && link.ActorId == actor.Id, token));
            }
            finally
            {
                foreach (var response in responses) response.Dispose();
            }
        }
        finally
        {
            await TestDatabase.DeleteTestDatabaseAsync(connectionString);
        }
    }
}
