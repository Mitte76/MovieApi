using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using MovieCore.DTOs.Query;
using MovieCore.DTOs.Read;
using MovieCore.Models;
using MovieData;

namespace MovieApiTests
{
    public class GenrePagingTests
    {
        [Fact]
        public async Task GetGenres_V2ReturnsOrderedPagesAndV1ReturnsAllGenres()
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

                context.Set<Genre>().AddRange(
                    new Genre { GenreName = "003 Paging genre" },
                    new Genre { GenreName = "001 Paging genre" },
                    new Genre { GenreName = "002 Paging genre" }
                );
                await context.SaveChangesAsync(cancellationToken);
                var genres = await context.Set<Genre>().AsNoTracking()
                    .OrderBy(genre => genre.GenreName)
                    .ToListAsync(cancellationToken);
                var totalPages = (genres.Count + 1) / 2;

                var firstPage = await client.GetFromJsonAsync<PagedResult<GenreDto>>(
                    "/api/v2/genres?page=1&pageSize=2", cancellationToken
                );
                Assert.NotNull(firstPage);
                Assert.Equal(new[] { "001 Paging genre", "002 Paging genre" },
                    firstPage.Items.Select(genre => genre.GenreName));
                Assert.Equal(genres.Count, firstPage.TotalItems);
                Assert.Equal(1, firstPage.CurrentPage);
                Assert.Equal(2, firstPage.PageSize);
                Assert.Equal(totalPages, firstPage.TotalPages);

                var secondPage = await client.GetFromJsonAsync<PagedResult<GenreDto>>(
                    "/api/v2/genres?page=2&pageSize=2", cancellationToken
                );
                Assert.NotNull(secondPage);
                Assert.Equal(genres.Skip(2).Take(2).Select(genre => genre.Id),
                    secondPage.Items.Select(genre => genre.Id));
                Assert.Equal("003 Paging genre", secondPage.Items[0].GenreName);
                Assert.Equal(genres.Count, secondPage.TotalItems);
                Assert.Equal(2, secondPage.CurrentPage);
                Assert.Equal(totalPages, secondPage.TotalPages);

                var lastPage = await client.GetFromJsonAsync<PagedResult<GenreDto>>(
                    $"/api/v2/genres?page={totalPages}&pageSize=2", cancellationToken
                );
                Assert.NotNull(lastPage);
                Assert.Equal(genres.Skip((totalPages - 1) * 2).Select(genre => genre.Id),
                    lastPage.Items.Select(genre => genre.Id));
                Assert.Equal(totalPages, lastPage.CurrentPage);
                Assert.Equal(genres.Count, lastPage.TotalItems);
                Assert.Equal(totalPages, lastPage.TotalPages);

                var emptyPage = await client.GetFromJsonAsync<PagedResult<GenreDto>>(
                    "/api/v2/genres?page=2147483647&pageSize=100", cancellationToken
                );
                Assert.NotNull(emptyPage);
                Assert.Empty(emptyPage.Items);
                Assert.Equal(genres.Count, emptyPage.TotalItems);
                Assert.Equal(int.MaxValue, emptyPage.CurrentPage);
                Assert.Equal(100, emptyPage.PageSize);
                Assert.Equal((genres.Count + 99) / 100, emptyPage.TotalPages);

                var defaults = await client.GetFromJsonAsync<PagedResult<GenreDto>>(
                    "/api/v2/genres", cancellationToken
                );
                Assert.NotNull(defaults);
                Assert.Equal(1, defaults.CurrentPage);
                Assert.Equal(10, defaults.PageSize);
                Assert.Equal(genres.Take(10).Select(genre => genre.Id),
                    defaults.Items.Select(genre => genre.Id));

                var limits = await client.GetFromJsonAsync<PagedResult<GenreDto>>(
                    "/api/v2/genres?page=0&pageSize=101", cancellationToken
                );
                Assert.NotNull(limits);
                Assert.Equal(1, limits.CurrentPage);
                Assert.Equal(100, limits.PageSize);
                Assert.Equal(genres.Count, limits.TotalItems);
                Assert.Equal(genres.Take(100).Select(genre => genre.Id),
                    limits.Items.Select(genre => genre.Id));

                var v1Genres = await client.GetFromJsonAsync<List<GenreDto>>(
                    "/api/v1/genres?page=2&pageSize=1", cancellationToken
                );
                Assert.NotNull(v1Genres);
                Assert.Equal(genres.Select(genre => genre.Id), v1Genres.Select(genre => genre.Id));
            }
            finally
            {
                await TestDatabase.DeleteTestDatabaseAsync(connectionString);
            }
        }
    }
}
