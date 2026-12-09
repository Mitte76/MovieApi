using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using MovieCore.DTOs.Query;
using MovieCore.DTOs.Read;
using MovieCore.Models;
using MovieData;

namespace MovieApiTests
{
    public class MoviePagingTests
    {
        [Fact]
        public async Task MovieLists_V2ReturnsFilteredPagesAndV1ReturnsAllMovies()
        {
            var connectionString = TestDatabase.CreateConnectionString();
            var cancellationToken = TestContext.Current.CancellationToken;

            try
            {
                await TestDatabase.CreateTestDatabaseAsync(connectionString);
                using var factory = TestApiFactory.CreateFactory(connectionString);
                using var client = factory.CreateClient();

                var options = new DbContextOptionsBuilder<MovieApiContext>()
                    .UseSqlServer(connectionString)
                    .Options;
                await using var context = new MovieApiContext(options);
                var movies = Enumerable.Range(1, 3)
                    .Select(number => new Movie
                    {
                        Title = $"Paging test {number}",
                        Year = "9876",
                        Duration = "90min",
                    })
                    .ToList();
                context.Movies.AddRange(movies);
                await context.SaveChangesAsync(cancellationToken);

                var page = await client.GetFromJsonAsync<PagedResult<MovieDetailedDto>>(
                    "/api/v2/movies?year=9876&page=2&pageSize=2",
                    cancellationToken
                );
                Assert.NotNull(page);
                Assert.Equal(3, page.TotalItems);
                Assert.Equal(2, page.CurrentPage);
                Assert.Equal(2, page.PageSize);
                Assert.Equal(2, page.TotalPages);
                Assert.Equal(new[] { movies[2].Id }, page.Items.Select(movie => movie.Id));

                var beyondLastPage = await client.GetFromJsonAsync<PagedResult<MovieDetailedDto>>(
                    "/api/v2/movies?year=9876&page=2147483647&pageSize=100",
                    cancellationToken
                );
                Assert.NotNull(beyondLastPage);
                Assert.Empty(beyondLastPage.Items);
                Assert.Equal(3, beyondLastPage.TotalItems);
                Assert.Equal(1, beyondLastPage.TotalPages);
                Assert.Equal(int.MaxValue, beyondLastPage.CurrentPage);

                var defaults = await client.GetFromJsonAsync<PagedResult<MovieDetailedDto>>(
                    "/api/v2/movies?year=9876",
                    cancellationToken
                );
                Assert.NotNull(defaults);
                Assert.Equal(1, defaults.CurrentPage);
                Assert.Equal(10, defaults.PageSize);
                Assert.Equal(1, defaults.TotalPages);
                Assert.Equal(3, defaults.Items.Count);

                var limits = await client.GetFromJsonAsync<PagedResult<MovieDetailedDto>>(
                    "/api/v2/movies?year=9876&page=0&pageSize=101",
                    cancellationToken
                );
                Assert.NotNull(limits);
                Assert.Equal(1, limits.CurrentPage);
                Assert.Equal(100, limits.PageSize);
                Assert.Equal(3, limits.Items.Count);

                var empty = await client.GetFromJsonAsync<PagedResult<MovieDetailedDto>>(
                    "/api/v2/movies?year=9875",
                    cancellationToken
                );
                Assert.NotNull(empty);
                Assert.Equal(0, empty.TotalItems);
                Assert.Equal(0, empty.TotalPages);
                Assert.Empty(empty.Items);

                var v1Movies = await client.GetFromJsonAsync<List<MovieDetailedDto>>(
                    "/api/v1/movies?year=9876&page=2&pageSize=1",
                    cancellationToken
                );
                Assert.NotNull(v1Movies);
                Assert.Equal(movies.Select(movie => movie.Id).Order(), v1Movies.Select(movie => movie.Id).Order());
            }
            finally
            {
                await TestDatabase.DeleteTestDatabaseAsync(connectionString);
            }
        }
    }
}
