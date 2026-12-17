using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MovieCore.DTOs.Query;
using MovieCore.DTOs.Read;
using MovieCore.Models;
using MovieData;

namespace MovieApiTests
{
    public class ActorPagingTests
    {
        [Fact]
        public async Task GetActors_V2ReturnsPagesAndV1ReturnsAllActors()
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

                context.Actors.AddRange(
                    Enumerable.Range(1, 3).Select(number => new Actor
                    {
                        Name = $"Paging actor {number}",
                        BirthYear = "1980",
                    })
                );
                await context.SaveChangesAsync(cancellationToken);
                var actorIds = await context.Actors.OrderBy(actor => actor.Id)
                    .Select(actor => actor.Id)
                    .ToListAsync(cancellationToken);
                var totalPages = (actorIds.Count + 1) / 2;

                var page = await client.GetFromJsonAsync<PagedResult<ActorDetailedDto>>(
                    "/api/v2/actors?page=2&pageSize=2",
                    cancellationToken
                );
                Assert.NotNull(page);
                Assert.Equal(actorIds.Count, page.TotalItems);
                Assert.Equal(2, page.CurrentPage);
                Assert.Equal(2, page.PageSize);
                Assert.Equal(totalPages, page.TotalPages);
                Assert.Equal(actorIds.Skip(2).Take(2), page.Items.Select(actor => actor.Id));

                var lastPage = await client.GetFromJsonAsync<PagedResult<ActorDetailedDto>>(
                    $"/api/v2/actors?page={totalPages}&pageSize=2",
                    cancellationToken
                );
                Assert.NotNull(lastPage);
                Assert.Equal(totalPages, lastPage.CurrentPage);
                Assert.Equal(actorIds.Count, lastPage.TotalItems);
                Assert.Equal(actorIds.Skip((totalPages - 1) * 2), lastPage.Items.Select(actor => actor.Id));

                var emptyPage = await client.GetFromJsonAsync<PagedResult<ActorDetailedDto>>(
                    "/api/v2/actors?page=2147483647&pageSize=100",
                    cancellationToken
                );
                Assert.NotNull(emptyPage);
                Assert.Empty(emptyPage.Items);
                Assert.Equal(actorIds.Count, emptyPage.TotalItems);
                Assert.Equal(int.MaxValue, emptyPage.CurrentPage);
                Assert.Equal(100, emptyPage.PageSize);
                Assert.Equal((actorIds.Count + 99) / 100, emptyPage.TotalPages);

                var defaults = await client.GetFromJsonAsync<PagedResult<ActorDetailedDto>>(
                    "/api/v2/actors",
                    cancellationToken
                );
                Assert.NotNull(defaults);
                Assert.Equal(1, defaults.CurrentPage);
                Assert.Equal(10, defaults.PageSize);
                Assert.Equal(actorIds.Take(10), defaults.Items.Select(actor => actor.Id));

                var limits = await client.GetFromJsonAsync<PagedResult<ActorDetailedDto>>(
                    "/api/v2/actors?page=0&pageSize=101",
                    cancellationToken
                );
                Assert.NotNull(limits);
                Assert.Equal(1, limits.CurrentPage);
                Assert.Equal(100, limits.PageSize);
                Assert.Equal(actorIds.Take(100), limits.Items.Select(actor => actor.Id));

                var v1Actors = await client.GetFromJsonAsync<List<ActorDetailedDto>>(
                    "/api/v1/actors?page=2&pageSize=1",
                    cancellationToken
                );
                Assert.NotNull(v1Actors);
                Assert.Equal(actorIds, v1Actors.Select(actor => actor.Id).Order());
            }
            finally
            {
                await TestDatabase.DeleteTestDatabaseAsync(connectionString);
            }
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task GetActors_V2RespectsIncludeMoviesOnPagedResults(bool includeMovies)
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

                var actor = new Actor { Name = "Paging actor", BirthYear = "1980" };
                var movie = new Movie { Title = "Paging movie", ReleaseDate = new DateOnly(2020, 1, 1), Duration = "90min" };
                context.MovieActors.Add(new MovieActor { Actor = actor, Movie = movie });
                await context.SaveChangesAsync(cancellationToken);
                var position = await context.Actors.CountAsync(item => item.Id <= actor.Id, cancellationToken);

                var result = await client.GetFromJsonAsync<JsonElement>(
                    $"/api/v2/actors?page={position}&pageSize=1&includeMovies={includeMovies.ToString().ToLowerInvariant()}",
                    cancellationToken
                );
                Assert.Equal(position, result.GetProperty("currentPage").GetInt32());
                Assert.Equal(1, result.GetProperty("pageSize").GetInt32());
                var savedActor = Assert.Single(result.GetProperty("items").EnumerateArray());
                Assert.Equal(actor.Id, savedActor.GetProperty("id").GetInt32());
                Assert.Equal(actor.Name, savedActor.GetProperty("name").GetString());

                if (includeMovies)
                {
                    var savedMovie = Assert.Single(savedActor.GetProperty("movies").EnumerateArray());
                    Assert.Equal(movie.Id, savedMovie.GetProperty("id").GetInt32());
                    Assert.Equal(movie.Title, savedMovie.GetProperty("title").GetString());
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
