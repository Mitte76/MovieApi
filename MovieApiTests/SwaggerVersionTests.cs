using System.Net.Http.Json;
using System.Text.Json;

namespace MovieApiTests
{
    public class SwaggerVersionTests
    {
        [Fact]
        public async Task VersionedRoutes_HandleMissingAndUnsupportedVersions()
        {
            var connectionString = TestDatabase.CreateConnectionString();
            var cancellationToken = TestContext.Current.CancellationToken;

            try
            {
                await TestDatabase.CreateTestDatabaseAsync(connectionString);
                using var factory = TestApiFactory.CreateFactory(connectionString);
                using var client = factory.CreateClient();

                using var missingVersion = await client.GetAsync("/api/movies", cancellationToken);
                Assert.Equal(System.Net.HttpStatusCode.NotFound, missingVersion.StatusCode);

                using var unsupportedVersion = await client.GetAsync("/api/v3/movies", cancellationToken);
                Assert.Equal(System.Net.HttpStatusCode.NotFound, unsupportedVersion.StatusCode);
            }
            finally
            {
                await TestDatabase.DeleteTestDatabaseAsync(connectionString);
            }
        }

        [Fact]
        public async Task Swagger_ShowsSeparateDocumentsForBothApiVersions()
        {
            var connectionString = TestDatabase.CreateConnectionString();
            var cancellationToken = TestContext.Current.CancellationToken;

            try
            {
                await TestDatabase.CreateTestDatabaseAsync(connectionString);
                using var factory = TestApiFactory.CreateFactory(connectionString);
                using var client = factory.CreateClient();

                var v1 = await client.GetFromJsonAsync<JsonElement>(
                    "/swagger/v1/swagger.json",
                    cancellationToken
                );
                var v2 = await client.GetFromJsonAsync<JsonElement>(
                    "/swagger/v2/swagger.json",
                    cancellationToken
                );

                Assert.Equal("1.0", v1.GetProperty("info").GetProperty("version").GetString());
                Assert.Equal("2.0", v2.GetProperty("info").GetProperty("version").GetString());
                foreach (var (doc, version) in new[] { (v1, 1), (v2, 2) })
                {
                    var schema = doc.GetProperty("paths")
                        .GetProperty($"/api/v{version}/Movies/{{id}}")
                        .GetProperty("patch")
                        .GetProperty("requestBody")
                        .GetProperty("content")
                        .GetProperty("application/json-patch+json")
                        .GetProperty("schema");
                    Assert.Equal("array", schema.GetProperty("type").GetString());
                    var movieReviewsPath = doc.GetProperty("paths")
                        .GetProperty($"/api/v{version}/Movies/{{movieId}}/reviews");
                    Assert.True(movieReviewsPath.TryGetProperty("get", out var getReviews));
                    Assert.True(movieReviewsPath.TryGetProperty("post", out var postReview));
                    Assert.False(string.IsNullOrWhiteSpace(getReviews.GetProperty("summary").GetString()));
                    Assert.False(string.IsNullOrWhiteSpace(postReview.GetProperty("summary").GetString()));
                    Assert.True(
                        postReview.GetProperty("requestBody").GetProperty("content")
                            .GetProperty("application/json").GetProperty("schema")
                            .GetProperty("$ref").GetString()!.Contains("MovieReviewCreateDto", StringComparison.Ordinal)
                    );
                    var reviewCreateSchema = doc.GetProperty("components").GetProperty("schemas")
                        .GetProperty("MovieReviewCreateDto");
                    Assert.Contains("review values", reviewCreateSchema.GetProperty("description").GetString());
                    Assert.Contains(
                        "rating", reviewCreateSchema.GetProperty("properties").GetProperty("rating")
                            .GetProperty("description").GetString()
                    );
                }

                foreach (var resource in new[] { "Movies", "Actors", "Genres", "Reviews" })
                {
                    Assert.True(
                        v1.GetProperty("paths").TryGetProperty($"/api/v1/{resource}", out _)
                    );
                    Assert.False(
                        v1.GetProperty("paths").TryGetProperty($"/api/v2/{resource}", out _)
                    );
                    Assert.True(
                        v2.GetProperty("paths").TryGetProperty($"/api/v2/{resource}", out _)
                    );
                    Assert.False(
                        v2.GetProperty("paths").TryGetProperty($"/api/v1/{resource}", out _)
                    );
                }

                var v1MovieParameters = v1.GetProperty("paths")
                    .GetProperty("/api/v1/Movies")
                    .GetProperty("get")
                    .GetProperty("parameters")
                    .EnumerateArray();
                var v2MovieParameters = v2.GetProperty("paths")
                    .GetProperty("/api/v2/Movies")
                    .GetProperty("get")
                    .GetProperty("parameters")
                    .EnumerateArray();
                Assert.DoesNotContain(
                    v1MovieParameters,
                    parameter =>
                        string.Equals(
                            parameter.GetProperty("name").GetString(),
                            "page",
                            StringComparison.OrdinalIgnoreCase
                        )
                );
                Assert.Contains(
                    v2MovieParameters,
                    parameter =>
                        string.Equals(
                            parameter.GetProperty("name").GetString(),
                            "page",
                            StringComparison.OrdinalIgnoreCase
                        )
                );
                Assert.Contains(
                    v2MovieParameters,
                    parameter =>
                        string.Equals(
                            parameter.GetProperty("name").GetString(),
                            "pageSize",
                            StringComparison.OrdinalIgnoreCase
                        )
                );

                var ui = await client.GetStringAsync("/swagger/index.html", cancellationToken);
                Assert.Contains("index.js", ui);
                var initializer = await client.GetStringAsync(
                    "/swagger/index.js",
                    cancellationToken
                );
                Assert.Contains("v1/swagger.json", initializer);
                Assert.Contains("v2/swagger.json", initializer);
                Assert.Contains("V2 (with pagination)", initializer);
            }
            finally
            {
                await TestDatabase.DeleteTestDatabaseAsync(connectionString);
            }
        }
    }
}
