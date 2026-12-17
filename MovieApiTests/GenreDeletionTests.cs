using Microsoft.EntityFrameworkCore;
using MovieCore.Models;
using MovieData;
using MovieData.Repositories;
using MovieServices.Genres;

namespace MovieApiTests;

public class GenreDeletionTests
{
    [Fact]
    public async Task DeleteGenre_RemovesLinksButKeepsMoviesAndOtherGenres()
    {
        var connectionString = TestDatabase.CreateConnectionString();
        var options = new DbContextOptionsBuilder<MovieApiContext>().UseSqlServer(connectionString).Options;

        try
        {
            await TestDatabase.CreateTestDatabaseAsync(connectionString);
            int removedGenreId;
            int remainingGenreId;
            int firstMovieId;
            int secondMovieId;
            await using (var context = new MovieApiContext(options))
            {
                var removedGenre = new Genre { GenreName = "Drama" };
                var remainingGenre = new Genre { GenreName = "Comedy" };
                var firstMovie = new Movie { Title = "First", ReleaseDate = new DateOnly(2020, 1, 1), Duration = "90", Genres = [removedGenre] };
                var secondMovie = new Movie { Title = "Second", ReleaseDate = new DateOnly(2021, 1, 1), Duration = "100", Genres = [removedGenre, remainingGenre] };
                context.Movies.AddRange(firstMovie, secondMovie);
                await context.SaveChangesAsync(TestContext.Current.CancellationToken);
                removedGenreId = removedGenre.Id;
                remainingGenreId = remainingGenre.Id;
                firstMovieId = firstMovie.Id;
                secondMovieId = secondMovie.Id;
            }

            await using (var context = new MovieApiContext(options))
            {
                var service = new GenreService(new UnitOfWork(context));
                var result = await service.DeleteGenreAsync(removedGenreId);
                Assert.True(result.IsSuccess);
                Assert.True(result.Value);
            }

            await using (var context = new MovieApiContext(options))
            {
                var movies = await context.Movies.Include(movie => movie.Genres)
                    .Where(movie => movie.Id == firstMovieId || movie.Id == secondMovieId)
                    .ToListAsync(TestContext.Current.CancellationToken);
                Assert.Equal(2, movies.Count);
                Assert.Empty(Assert.Single(movies, movie => movie.Id == firstMovieId).Genres);
                var remaining = Assert.Single(Assert.Single(movies, movie => movie.Id == secondMovieId).Genres);
                Assert.Equal(remainingGenreId, remaining.Id);
                Assert.False(await context.Set<Genre>().AnyAsync(genre => genre.Id == removedGenreId, TestContext.Current.CancellationToken));
                Assert.True(await context.Set<Genre>().AnyAsync(genre => genre.Id == remainingGenreId, TestContext.Current.CancellationToken));
            }
        }
        finally
        {
            await TestDatabase.DeleteTestDatabaseAsync(connectionString);
        }
    }
}
