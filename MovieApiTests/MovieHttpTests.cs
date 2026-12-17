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

namespace MovieApiTests;

public class MovieHttpTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task Movies_CreateUpdateValidateAndManageActors(int version)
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
                .UseSqlServer(connectionString)
                .Options;
            await using var context = new MovieApiContext(options);
            var genre = new Genre { GenreName = "HTTP Movie Genre" };
            var replacementGenre = new Genre { GenreName = "HTTP Replacement Genre" };
            var actor = new Actor { Name = "HTTP First Actor", BirthYear = "1980" };
            var secondActor = new Actor { Name = "HTTP Second Actor", BirthYear = "1981" };
            var thirdActor = new Actor { Name = "HTTP Third Actor", BirthYear = "1982" };
            context.Set<Genre>().AddRange(genre, replacementGenre);
            context.Actors.AddRange(actor, secondActor, thirdActor);
            await context.SaveChangesAsync(token);

            var invalidCreate = new MovieCreateDto
            {
                Title = "Invalid movie",
                ReleaseDate = new DateOnly(2020, 1, 1),
                Duration = "90",
                GenreIds = [int.MaxValue],
                ActorIds = [int.MaxValue],
            };
            using var invalidCreateResponse = await client.PostAsJsonAsync(
                path,
                invalidCreate,
                token
            );
            await AssertRelatedIdErrorsAsync(invalidCreateResponse, token);
            Assert.False(
                await context.Movies.AnyAsync(movie => movie.Title == "Invalid movie", token)
            );

            var create = new MovieCreateDto
            {
                Title = "HTTP Movie",
                ReleaseDate = new DateOnly(2020, 1, 1),
                Duration = "90",
                GenreIds = [genre.Id, genre.Id],
                ActorIds = [actor.Id, actor.Id],
                Details = new DetailsDto
                {
                    BudgetMin = 100,
                    BudgetMax = 100,
                    Synopsis = "Original",
                    Language = "English",
                },
            };
            using var createdResponse = await client.PostAsJsonAsync(path, create, token);
            Assert.Equal(HttpStatusCode.Created, createdResponse.StatusCode);
            var created = await createdResponse.Content.ReadFromJsonAsync<MovieDto>(token);
            Assert.NotNull(created);
            Assert.True(created.Id > 0);
            Assert.Equal(genre.Id, Assert.Single(created.Genres).Id);
            Assert.NotNull(createdResponse.Headers.Location);
            Assert.EndsWith(
                $"{path}/{created.Id}",
                createdResponse.Headers.Location.ToString(),
                StringComparison.OrdinalIgnoreCase
            );
            var moviePath = $"{path}/{created.Id}";
            using var unsupportedMediaTypeRequest = new HttpRequestMessage(HttpMethod.Get, moviePath);
            unsupportedMediaTypeRequest.Headers.Accept.ParseAdd("application/xml");
            using var unsupportedMediaTypeResponse = await client.SendAsync(
                unsupportedMediaTypeRequest,
                token
            );
            Assert.Equal(HttpStatusCode.NotAcceptable, unsupportedMediaTypeResponse.StatusCode);

            using var invalidUpdate = await client.PutAsJsonAsync(
                moviePath,
                new UpdateMovieDto
                {
                    Title = "Should not be saved",
                    ReleaseDate = new DateOnly(2022, 1, 1),
                    Duration = "100",
                    GenreIds = [int.MaxValue],
                    ActorIds = [int.MaxValue],
                },
                token
            );
            await AssertRelatedIdErrorsAsync(invalidUpdate, token);
            var unchanged = await client.GetFromJsonAsync<MovieDetailedDto>(
                $"{moviePath}/details",
                token
            );
            Assert.NotNull(unchanged);
            Assert.Equal("HTTP Movie", unchanged.Title);
            Assert.Equal(genre.Id, Assert.Single(unchanged.Genres!).Id);
            Assert.Equal(actor.Id, Assert.Single(unchanged.Actors!).Id);
            Assert.Equal("Original", unchanged.Details!.Synopsis);

            using var addActor = await client.PostAsJsonAsync(
                $"{moviePath}/actors",
                new MovieActorCreateDto { ActorId = secondActor.Id, Role = "Lead" },
                token
            );
            Assert.Equal(HttpStatusCode.Created, addActor.StatusCode);
            var association = await addActor.Content.ReadFromJsonAsync<MovieActorDto>(token);
            Assert.NotNull(association);
            Assert.Equal(("HTTP Second Actor", "Lead"), (association.ActorName, association.Role));
            Assert.NotNull(addActor.Headers.Location);
            Assert.EndsWith(
                moviePath,
                addActor.Headers.Location.ToString(),
                StringComparison.OrdinalIgnoreCase
            );

            using var duplicate = await client.PostAsJsonAsync(
                $"{moviePath}/actors",
                new MovieActorCreateDto { ActorId = secondActor.Id, Role = "Lead" },
                token
            );
            await AssertProblemDetailsAsync(
                duplicate,
                HttpStatusCode.Conflict,
                "Conflict",
                "This actor is already linked to the movie.",
                token
            );

            using var addWithoutRole = await client.PostAsync(
                $"{moviePath}/actors/{thirdActor.Id}",
                null,
                token
            );
            Assert.Equal(HttpStatusCode.Created, addWithoutRole.StatusCode);
            var withoutRole = await addWithoutRole.Content.ReadFromJsonAsync<MovieActorDto>(token);
            Assert.NotNull(withoutRole);
            Assert.Equal("HTTP Third Actor", withoutRole.ActorName);
            Assert.Null(withoutRole.Role);

            using var missingActor = await client.PostAsync(
                $"{moviePath}/actors/{int.MaxValue}",
                null,
                token
            );
            await AssertProblemDetailsAsync(
                missingActor,
                HttpStatusCode.NotFound,
                "Resource not found",
                $"Actor {int.MaxValue} was not found.",
                token
            );
            using var missingMovie = await client.PostAsync(
                $"{path}/{int.MaxValue}/actors/{secondActor.Id}",
                null,
                token
            );
            await AssertProblemDetailsAsync(
                missingMovie,
                HttpStatusCode.NotFound,
                "Resource not found",
                $"Movie {int.MaxValue} was not found.",
                token
            );

            using var roleUpdate = await client.PutAsJsonAsync(
                $"{moviePath}/actors/{secondActor.Id}",
                new MovieActorUpdateDto { Role = "Supporting" },
                token
            );
            Assert.Equal(HttpStatusCode.NoContent, roleUpdate.StatusCode);
            using var missingRole = await client.PutAsJsonAsync(
                $"{moviePath}/actors/{int.MaxValue}",
                new MovieActorUpdateDto { Role = "Lead" },
                token
            );
            await AssertProblemDetailsAsync(
                missingRole,
                HttpStatusCode.NotFound,
                "Resource not found",
                "Movie-actor association not found.",
                token
            );

            using var update = await client.PutAsJsonAsync(
                moviePath,
                new UpdateMovieDto
                {
                    Title = "HTTP Updated Movie",
                    ReleaseDate = new DateOnly(2021, 1, 1),
                    Duration = "110",
                    GenreIds = [replacementGenre.Id],
                    ActorIds = [secondActor.Id],
                    Details = new UpdateMovieDetailsDto
                    {
                        BudgetMin = 200,
                        BudgetMax = 300,
                        Synopsis = "Updated",
                        Language = "Swedish",
                    },
                },
                token
            );
            Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);
            var updated = await client.GetFromJsonAsync<MovieDetailedDto>(
                $"{moviePath}/details",
                token
            );
            Assert.NotNull(updated);
            Assert.Equal(
                ("HTTP Updated Movie", new DateOnly(2021, 1, 1), "110"),
                (updated.Title, updated.ReleaseDate, updated.Duration)
            );
            Assert.Equal(replacementGenre.Id, Assert.Single(updated.Genres!).Id);
            Assert.Equal(secondActor.Id, Assert.Single(updated.Actors!).Id);
            Assert.Equal("Supporting", Assert.Single(updated.MovieActors!).Role);
            Assert.Equal(
                (200L, 300L, "Updated", "Swedish"),
                (updated.Details!.BudgetMin, updated.Details.BudgetMax, updated.Details.Synopsis, updated.Details.Language)
            );

            using var removeDetails = await client.PutAsJsonAsync(
                moviePath,
                new UpdateMovieDto
                {
                    Title = "HTTP Updated Movie",
                    ReleaseDate = new DateOnly(2021, 1, 1),
                    Duration = "110",
                    GenreIds = [replacementGenre.Id],
                    ActorIds = [secondActor.Id],
                },
                token
            );
            Assert.Equal(HttpStatusCode.NoContent, removeDetails.StatusCode);
            var noDetails = await client.GetFromJsonAsync<MovieDetailedDto>(
                $"{moviePath}/details",
                token
            );
            Assert.NotNull(noDetails);
            Assert.Null(noDetails.Details);

            using var delete = await client.DeleteAsync(moviePath, token);
            Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
            using var missingGet = await client.GetAsync(moviePath, token);
            await AssertProblemDetailsAsync(
                missingGet,
                HttpStatusCode.NotFound,
                "Resource not found",
                "Movie not found.",
                token
            );
            using var missingUpdate = await client.PutAsJsonAsync(
                moviePath,
                new UpdateMovieDto
                {
                    Title = "Missing",
                    ReleaseDate = new DateOnly(2020, 1, 1),
                    Duration = "90",
                },
                token
            );
            await AssertProblemDetailsAsync(
                missingUpdate,
                HttpStatusCode.NotFound,
                "Resource not found",
                "Movie not found.",
                token
            );
            using var missingDelete = await client.DeleteAsync(moviePath, token);
            await AssertProblemDetailsAsync(
                missingDelete,
                HttpStatusCode.NotFound,
                "Resource not found",
                "Movie not found.",
                token
            );
        }
        finally
        {
            await TestDatabase.DeleteTestDatabaseAsync(connectionString);
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task MovieReads_RespectIncludeFlagsAndReturnCompleteDetails(int version)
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
                .UseSqlServer(connectionString)
                .Options;
            await using var context = new MovieApiContext(options);
            var genre = new Genre { GenreName = "Include Test Genre" };
            var actor = new Actor { Name = "Include Test Actor", BirthYear = "1980" };
            context.Set<Genre>().Add(genre);
            context.Actors.Add(actor);
            await context.SaveChangesAsync(token);

            using var createResponse = await client.PostAsJsonAsync(
                path,
                new MovieCreateDto
                {
                    Title = "Include Test Movie",
                    ReleaseDate = new DateOnly(2020, 1, 1),
                    Duration = "90",
                    GenreIds = [genre.Id],
                    Details = new DetailsDto
                    {
                        BudgetMin = 100,
                        BudgetMax = 100,
                        Synopsis = "A story",
                        Language = "English",
                    },
                },
                token
            );
            Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
            var created = await createResponse.Content.ReadFromJsonAsync<MovieDto>(token);
            Assert.NotNull(created);
            var moviePath = $"{path}/{created.Id}";

            using var reviewResponse = await client.PostAsJsonAsync(
                $"/api/v{version}/reviews",
                new ReviewCreateDto
                {
                    MovieId = created.Id,
                    Rating = 5,
                    ReviewerName = "Reviewer",
                    Comment = "Excellent",
                },
                token
            );
            Assert.Equal(HttpStatusCode.Created, reviewResponse.StatusCode);

            using var associationResponse = await client.PostAsJsonAsync(
                $"{moviePath}/actors",
                new MovieActorCreateDto { ActorId = actor.Id, Role = "Lead" },
                token
            );
            Assert.Equal(HttpStatusCode.Created, associationResponse.StatusCode);

            using var detailsResponse = await client.GetAsync($"{moviePath}/details", token);
            Assert.Equal(HttpStatusCode.OK, detailsResponse.StatusCode);
            var details = await detailsResponse.Content.ReadFromJsonAsync<MovieDetailedDto>(token);
            Assert.NotNull(details);
            Assert.Equal("Include Test Movie", details.Title);
            Assert.Equal("A story", details.Details!.Synopsis);
            Assert.Equal(
                (5, "Reviewer", "Excellent"),
                (
                    Assert.Single(details.Reviews!).Rating,
                    Assert.Single(details.Reviews).ReviewerName,
                    Assert.Single(details.Reviews).Comment
                )
            );
            Assert.Equal("Include Test Genre", Assert.Single(details.Genres!).GenreName);
            Assert.Equal("Include Test Actor", Assert.Single(details.Actors!).Name);
            Assert.Equal(
                ("Include Test Actor", "Lead"),
                (
                    Assert.Single(details.MovieActors!).ActorName,
                    Assert.Single(details.MovieActors).Role
                )
            );

            using var actorsOnlyResponse = await client.GetAsync(
                $"{moviePath}?showActors=true",
                token
            );
            Assert.Equal(HttpStatusCode.OK, actorsOnlyResponse.StatusCode);
            using var actorsOnlyJson = JsonDocument.Parse(
                await actorsOnlyResponse.Content.ReadAsStringAsync(token)
            );
            var actorsOnly = actorsOnlyJson.RootElement;
            Assert.True(actorsOnly.TryGetProperty("actors", out var actors));
            Assert.Equal("Include Test Actor", actors[0].GetProperty("name").GetString());
            Assert.False(actorsOnly.TryGetProperty("movieActors", out _));
            Assert.False(actorsOnly.TryGetProperty("genres", out _));
            Assert.False(actorsOnly.TryGetProperty("details", out _));
            Assert.False(actorsOnly.TryGetProperty("reviews", out _));

            using var otherRelationsResponse = await client.GetAsync(
                $"{moviePath}?showRoles=true&showGenre=true&showDetails=true&showReviews=true",
                token
            );
            Assert.Equal(HttpStatusCode.OK, otherRelationsResponse.StatusCode);
            using var otherRelationsJson = JsonDocument.Parse(
                await otherRelationsResponse.Content.ReadAsStringAsync(token)
            );
            var otherRelations = otherRelationsJson.RootElement;
            Assert.True(otherRelations.TryGetProperty("movieActors", out var movieActors));
            Assert.Equal("Lead", movieActors[0].GetProperty("role").GetString());
            Assert.True(otherRelations.TryGetProperty("genres", out var genres));
            Assert.Equal("Include Test Genre", genres[0].GetProperty("genreName").GetString());
            Assert.True(otherRelations.TryGetProperty("details", out _));
            Assert.True(otherRelations.TryGetProperty("reviews", out _));
            Assert.False(otherRelations.TryGetProperty("actors", out _));

            using var emptyCreateResponse = await client.PostAsJsonAsync(
                path,
                new MovieCreateDto
                {
                    Title = "Empty Relations Movie",
                    ReleaseDate = new DateOnly(2021, 1, 1),
                    Duration = "80",
                },
                token
            );
            Assert.Equal(HttpStatusCode.Created, emptyCreateResponse.StatusCode);
            var emptyMovie = await emptyCreateResponse.Content.ReadFromJsonAsync<MovieDto>(token);
            Assert.NotNull(emptyMovie);

            using var emptyDetailsResponse = await client.GetAsync(
                $"{path}/{emptyMovie.Id}/details",
                token
            );
            Assert.Equal(HttpStatusCode.OK, emptyDetailsResponse.StatusCode);
            using var emptyDetailsJson = JsonDocument.Parse(
                await emptyDetailsResponse.Content.ReadAsStringAsync(token)
            );
            var emptyDetails = emptyDetailsJson.RootElement;
            Assert.Empty(emptyDetails.GetProperty("genres").EnumerateArray());
            Assert.Empty(emptyDetails.GetProperty("reviews").EnumerateArray());
            Assert.Empty(emptyDetails.GetProperty("actors").EnumerateArray());
            Assert.Empty(emptyDetails.GetProperty("movieActors").EnumerateArray());
            Assert.False(emptyDetails.TryGetProperty("details", out _));
        }
        finally
        {
            await TestDatabase.DeleteTestDatabaseAsync(connectionString);
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task Movies_RejectMissingNullAndInvalidReleaseDatesWithoutSaving(int version)
    {
        var connectionString = TestDatabase.CreateConnectionString();
        var token = TestContext.Current.CancellationToken;
        var path = $"/api/v{version}/movies";
        var originalDate = new DateOnly(2020, 6, 15);

        try
        {
            await TestDatabase.CreateTestDatabaseAsync(connectionString);
            using var factory = TestApiFactory.CreateFactory(connectionString);
            using var client = factory.CreateClient();
            var options = new DbContextOptionsBuilder<MovieApiContext>()
                .UseSqlServer(connectionString).Options;
            await using var context = new MovieApiContext(options);
            var movie = new Movie
            {
                Title = "Original release date",
                ReleaseDate = originalDate,
                Duration = "90",
            };
            context.Movies.Add(movie);
            await context.SaveChangesAsync(token);
            var originalCount = await context.Movies.CountAsync(token);

            foreach (var value in new[] { "missing", "null", "not-a-date", "2023-02-29", "2020" })
            {
                var payload = new Dictionary<string, object?>
                {
                    ["title"] = "Rejected release date",
                    ["duration"] = "100",
                };
                if (value != "missing")
                {
                    payload["releaseDate"] = value == "null" ? null : value;
                }

                using var create = await client.PostAsJsonAsync(path, payload, token);
                await AssertReleaseDateBindingErrorAsync(create, token);
                Assert.Equal(originalCount, await context.Movies.CountAsync(token));
                Assert.False(await context.Movies.AnyAsync(item => item.Title == "Rejected release date", token));

                using var update = await client.PutAsJsonAsync($"{path}/{movie.Id}", payload, token);
                await AssertReleaseDateBindingErrorAsync(update, token);
                var unchanged = await client.GetFromJsonAsync<MovieDetailedDto>($"{path}/{movie.Id}/details", token);
                Assert.NotNull(unchanged);
                Assert.Equal((movie.Title, originalDate, "90"), (unchanged.Title, unchanged.ReleaseDate, unchanged.Duration));
            }
        }
        finally
        {
            await TestDatabase.DeleteTestDatabaseAsync(connectionString);
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task Movies_CreateAndUpdateRoundtripCompleteReleaseDates(int version)
    {
        var connectionString = TestDatabase.CreateConnectionString();
        var token = TestContext.Current.CancellationToken;
        var path = $"/api/v{version}/movies";
        var createDate = new DateOnly(2020, 2, 29);
        var updateDate = new DateOnly(2021, 12, 31);

        try
        {
            await TestDatabase.CreateTestDatabaseAsync(connectionString);
            using var factory = TestApiFactory.CreateFactory(connectionString);
            using var client = factory.CreateClient();
            using var create = await client.PostAsJsonAsync(path, new MovieCreateDto
            {
                Title = "Release date roundtrip",
                ReleaseDate = createDate,
                Duration = "90",
            }, token);
            Assert.Equal(HttpStatusCode.Created, create.StatusCode);
            var created = await create.Content.ReadFromJsonAsync<MovieDto>(token);
            Assert.NotNull(created);
            Assert.Equal(createDate, created.ReleaseDate);
            var moviePath = $"{path}/{created.Id}";
            var retrieved = await client.GetFromJsonAsync<MovieDetailedDto>($"{moviePath}/details", token);
            Assert.NotNull(retrieved);
            Assert.Equal(createDate, retrieved.ReleaseDate);

            using var update = await client.PutAsJsonAsync(moviePath, new UpdateMovieDto
            {
                Title = "Updated release date roundtrip",
                ReleaseDate = updateDate,
                Duration = "100",
            }, token);
            Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);
            var updated = await client.GetFromJsonAsync<MovieDetailedDto>($"{moviePath}/details", token);
            Assert.NotNull(updated);
            Assert.Equal(("Updated release date roundtrip", updateDate, "100"), (updated.Title, updated.ReleaseDate, updated.Duration));

            using var response = await client.GetAsync(moviePath, token);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(token));
            Assert.Equal("2021-12-31", json.RootElement.GetProperty("releaseDate").GetString());
            Assert.False(json.RootElement.TryGetProperty("year", out _));
            var options = new DbContextOptionsBuilder<MovieApiContext>()
                .UseSqlServer(connectionString).Options;
            await using var context = new MovieApiContext(options);
            var saved = await context.Movies.AsNoTracking().SingleAsync(movie => movie.Id == created.Id, token);
            Assert.Equal(updateDate, saved.ReleaseDate);
        }
        finally
        {
            await TestDatabase.DeleteTestDatabaseAsync(connectionString);
        }
    }

    private static async Task AssertReleaseDateBindingErrorAsync(HttpResponseMessage response, CancellationToken token)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(token);
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.BadRequest, problem.Status);
        Assert.NotEmpty(problem.Errors);
        Assert.Contains(problem.Errors, error =>
            error.Key.Contains("releaseDate", StringComparison.OrdinalIgnoreCase)
            || error.Value.Any(message => message.Contains("releaseDate", StringComparison.OrdinalIgnoreCase)));
    }

    private static async Task AssertProblemDetailsAsync(
        HttpResponseMessage response,
        HttpStatusCode expectedStatus,
        string expectedTitle,
        string expectedDetail,
        CancellationToken token
    )
    {
        Assert.Equal(expectedStatus, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(token);
        Assert.NotNull(problem);
        Assert.Equal((int)expectedStatus, problem.Status);
        Assert.Equal(expectedTitle, problem.Title);
        Assert.Equal(expectedDetail, problem.Detail);
    }

    private static async Task AssertRelatedIdErrorsAsync(
        HttpResponseMessage response,
        CancellationToken token
    )
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(token);
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.BadRequest, problem.Status);
        Assert.Equal(
            "One or more genre IDs do not exist.",
            Assert.Single(problem.Errors["GenreIds"])
        );
        Assert.Equal(
            "One or more actor IDs do not exist.",
            Assert.Single(problem.Errors["ActorIds"])
        );
    }
}
