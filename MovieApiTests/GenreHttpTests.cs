using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using MovieCore.DTOs.Create;
using MovieCore.DTOs.Read;

namespace MovieApiTests;

public class GenreHttpTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task Genre_CreateReadUpdateAndDelete(int version)
    {
        var path = $"/api/v{version}/genres";
        var connectionString = TestDatabase.CreateConnectionString();
        var cancellationToken = TestContext.Current.CancellationToken;

        try
        {
            await TestDatabase.CreateTestDatabaseAsync(connectionString);
            using var factory = TestApiFactory.CreateFactory(connectionString);
            using var client = factory.CreateClient();

            using var createResponse = await client.PostAsJsonAsync(
                path,
                new GenreCreateDto { GenreName = "  HTTP Test Genre  " },
                cancellationToken
            );

            Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
            var created = await createResponse.Content.ReadFromJsonAsync<GenreDto>(cancellationToken);
            Assert.NotNull(created);
            Assert.True(created.Id > 0);
            Assert.Equal("HTTP Test Genre", created.GenreName);
            Assert.NotNull(createResponse.Headers.Location);
            Assert.EndsWith($"{path}/{created.Id}", createResponse.Headers.Location.ToString(), StringComparison.OrdinalIgnoreCase);

            using var getResponse = await client.GetAsync(createResponse.Headers.Location, cancellationToken);
            Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
            var retrieved = await getResponse.Content.ReadFromJsonAsync<GenreDto>(cancellationToken);
            Assert.NotNull(retrieved);
            Assert.Equal(created.Id, retrieved.Id);
            Assert.Equal("HTTP Test Genre", retrieved.GenreName);

            using var updateResponse = await client.PutAsJsonAsync(
                $"{path}/{created.Id}",
                new GenreCreateDto { GenreName = "  HTTP Updated Genre  " },
                cancellationToken
            );
            Assert.Equal(HttpStatusCode.NoContent, updateResponse.StatusCode);

            var updated = await client.GetFromJsonAsync<GenreDto>(createResponse.Headers.Location, cancellationToken);
            Assert.NotNull(updated);
            Assert.Equal(created.Id, updated.Id);
            Assert.Equal("HTTP Updated Genre", updated.GenreName);

            using var deleteResponse = await client.DeleteAsync(createResponse.Headers.Location, cancellationToken);
            Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

            using var missingGet = await client.GetAsync(createResponse.Headers.Location, cancellationToken);
            await AssertProblemDetailsAsync(
                missingGet,
                HttpStatusCode.NotFound,
                "Resource not found",
                "Genre not found.",
                cancellationToken
            );
            using var missingUpdate = await client.PutAsJsonAsync(
                createResponse.Headers.Location,
                new GenreCreateDto { GenreName = "HTTP Updated Genre" },
                cancellationToken
            );
            await AssertProblemDetailsAsync(
                missingUpdate,
                HttpStatusCode.NotFound,
                "Resource not found",
                "Genre not found.",
                cancellationToken
            );
            using var missingDelete = await client.DeleteAsync(createResponse.Headers.Location, cancellationToken);
            await AssertProblemDetailsAsync(
                missingDelete,
                HttpStatusCode.NotFound,
                "Resource not found",
                "Genre not found.",
                cancellationToken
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
    public async Task Genre_DuplicateNamesReturnValidationProblemsWithoutChangingData(int version)
    {
        var path = $"/api/v{version}/genres";
        var connectionString = TestDatabase.CreateConnectionString();
        var cancellationToken = TestContext.Current.CancellationToken;

        try
        {
            await TestDatabase.CreateTestDatabaseAsync(connectionString);
            using var factory = TestApiFactory.CreateFactory(connectionString);
            using var client = factory.CreateClient();

            using var firstResponse = await client.PostAsJsonAsync(
                path, new GenreCreateDto { GenreName = "HTTP Original Genre" }, cancellationToken
            );
            Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
            var first = await firstResponse.Content.ReadFromJsonAsync<GenreDto>(cancellationToken);
            Assert.NotNull(first);

            using var secondResponse = await client.PostAsJsonAsync(
                path, new GenreCreateDto { GenreName = "HTTP Second Genre" }, cancellationToken
            );
            Assert.Equal(HttpStatusCode.Created, secondResponse.StatusCode);
            var second = await secondResponse.Content.ReadFromJsonAsync<GenreDto>(cancellationToken);
            Assert.NotNull(second);

            using var emptyCreate = await client.PostAsJsonAsync(
                path, new GenreCreateDto { GenreName = "   " }, cancellationToken
            );
            Assert.Equal(HttpStatusCode.BadRequest, emptyCreate.StatusCode);
            var emptyProblem = await emptyCreate.Content.ReadFromJsonAsync<ValidationProblemDetails>(cancellationToken);
            Assert.NotNull(emptyProblem);
            Assert.Contains(nameof(GenreCreateDto.GenreName), emptyProblem.Errors.Keys);

            using var duplicateCreate = await client.PostAsJsonAsync(
                path, new GenreCreateDto { GenreName = "  http original genre  " }, cancellationToken
            );
            await AssertDuplicateValidationProblemAsync(duplicateCreate, cancellationToken);

            using var duplicateUpdate = await client.PutAsJsonAsync(
                $"{path}/{second.Id}",
                new GenreCreateDto { GenreName = "  http original genre  " },
                cancellationToken
            );
            await AssertDuplicateValidationProblemAsync(duplicateUpdate, cancellationToken);

            var unchanged = await client.GetFromJsonAsync<GenreDto>($"{path}/{second.Id}", cancellationToken);
            Assert.NotNull(unchanged);
            Assert.Equal("HTTP Second Genre", unchanged.GenreName);

            using var sameNameUpdate = await client.PutAsJsonAsync(
                $"{path}/{first.Id}", new GenreCreateDto { GenreName = first.GenreName }, cancellationToken
            );
            Assert.Equal(HttpStatusCode.NoContent, sameNameUpdate.StatusCode);
        }
        finally
        {
            await TestDatabase.DeleteTestDatabaseAsync(connectionString);
        }
    }

    private static async Task AssertProblemDetailsAsync(
        HttpResponseMessage response,
        HttpStatusCode expectedStatus,
        string expectedTitle,
        string expectedDetail,
        CancellationToken cancellationToken
    )
    {
        Assert.Equal(expectedStatus, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(cancellationToken);
        Assert.NotNull(problem);
        Assert.Equal((int)expectedStatus, problem.Status);
        Assert.Equal(expectedTitle, problem.Title);
        Assert.Equal(expectedDetail, problem.Detail);
    }

    private static async Task AssertDuplicateValidationProblemAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(cancellationToken);
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.BadRequest, problem.Status);
        Assert.True(problem.Errors.TryGetValue(nameof(GenreCreateDto.GenreName), out var errors));
        Assert.Contains("Genre already exists", errors);
    }
}
