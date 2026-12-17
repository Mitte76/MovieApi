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

public class MovieGenreHttpTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task Movies_AcceptMultipleOrNoGenresAndRejectMissingGenreIds(int version)
    {
        var connectionString = TestDatabase.CreateConnectionString();
        var token = TestContext.Current.CancellationToken;
        var path = $"/api/v{version}/movies";

        try
        {
            await TestDatabase.CreateTestDatabaseAsync(connectionString);
            using var factory = TestApiFactory.CreateFactory(connectionString);
            using var client = factory.CreateClient();
            var options = new DbContextOptionsBuilder<MovieApiContext>()
                .UseSqlServer(connectionString).Options;
            await using var context = new MovieApiContext(options);
            var first = new Genre { GenreName = "Multiple genre first" };
            var second = new Genre { GenreName = "Multiple genre second" };
            context.Set<Genre>().AddRange(first, second);
            await context.SaveChangesAsync(token);

            using var createResponse = await client.PostAsJsonAsync(path, new MovieCreateDto
            {
                Title = "Multiple genres",
                ReleaseDate = new DateOnly(2020, 1, 1),
                Duration = "90",
                GenreIds = [first.Id, second.Id],
            }, token);
            Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
            var created = await createResponse.Content.ReadFromJsonAsync<MovieDto>(token);
            Assert.NotNull(created);
            Assert.Equal(new[] { first.Id, second.Id }.OrderBy(id => id), created.Genres.Select(genre => genre.Id).OrderBy(id => id));

            var moviePath = $"{path}/{created.Id}";
            var retrieved = await client.GetFromJsonAsync<MovieDetailedDto>($"{moviePath}/details", token);
            Assert.NotNull(retrieved);
            Assert.NotNull(retrieved.Genres);
            Assert.Equal(new[] { first.Id, second.Id }.OrderBy(id => id), retrieved.Genres.Select(genre => genre.Id).OrderBy(id => id));

            using var invalidCreate = await client.PostAsJsonAsync(path, new MovieCreateDto
            {
                Title = "Invalid genre movie",
                ReleaseDate = new DateOnly(2020, 1, 1),
                Duration = "90",
                GenreIds = [first.Id, int.MaxValue],
            }, token);
            await AssertMissingGenreProblemAsync(invalidCreate, token);
            Assert.False(await context.Movies.AnyAsync(movie => movie.Title == "Invalid genre movie", token));

            using var invalidUpdate = await client.PutAsJsonAsync(moviePath, new UpdateMovieDto
            {
                Title = "Must not be saved",
                ReleaseDate = new DateOnly(2021, 1, 1),
                Duration = "100",
                GenreIds = [int.MaxValue],
            }, token);
            await AssertMissingGenreProblemAsync(invalidUpdate, token);
            var unchanged = await client.GetFromJsonAsync<MovieDetailedDto>($"{moviePath}/details", token);
            Assert.NotNull(unchanged);
            Assert.Equal("Multiple genres", unchanged.Title);
            Assert.NotNull(unchanged.Genres);
            Assert.Equal(new[] { first.Id, second.Id }.OrderBy(id => id), unchanged.Genres.Select(genre => genre.Id).OrderBy(id => id));

            using var emptyUpdate = await client.PutAsJsonAsync(moviePath, new UpdateMovieDto
            {
                Title = "No genres",
                ReleaseDate = new DateOnly(2021, 1, 1),
                Duration = "100",
                GenreIds = [],
            }, token);
            Assert.Equal(HttpStatusCode.NoContent, emptyUpdate.StatusCode);
            var withoutGenres = await client.GetFromJsonAsync<MovieDetailedDto>($"{moviePath}/details", token);
            Assert.NotNull(withoutGenres);
            Assert.Equal("No genres", withoutGenres.Title);
            Assert.NotNull(withoutGenres.Genres);
            Assert.Empty(withoutGenres.Genres);

            using var emptyCreate = await client.PostAsJsonAsync(path, new MovieCreateDto
            {
                Title = "Created without genres",
                ReleaseDate = new DateOnly(2022, 1, 1),
                Duration = "80",
                GenreIds = [],
            }, token);
            Assert.Equal(HttpStatusCode.Created, emptyCreate.StatusCode);
            var createdWithoutGenres = await emptyCreate.Content.ReadFromJsonAsync<MovieDto>(token);
            Assert.NotNull(createdWithoutGenres);
            Assert.Empty(createdWithoutGenres.Genres);
        }
        finally
        {
            await TestDatabase.DeleteTestDatabaseAsync(connectionString);
        }
    }

    private static async Task AssertMissingGenreProblemAsync(HttpResponseMessage response, CancellationToken token)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(token);
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.BadRequest, problem.Status);
        Assert.Equal("One or more genre IDs do not exist.", Assert.Single(problem.Errors["GenreIds"]));
    }
}
