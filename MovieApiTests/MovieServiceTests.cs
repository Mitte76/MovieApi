using MovieCore.DTOs.Create;
using MovieCore.DTOs.Query;
using MovieCore.DTOs.Read;
using MovieCore.Models;
using MovieServices.Movies;

namespace MovieApiTests;

public class MovieServiceTests
{
    [Fact]
    public async Task CreateMovie_WithExistingRelatedIdsMapsAndSaves()
    {
        var uow = new ServiceTestUnitOfWork();
        uow.GenreRepository.Items = [new Genre { Id = 2, GenreName = "Drama" }];
        uow.ActorRepository.Items = [new Actor { Id = 3, Name = "Alice" }];
        var dto = new MovieCreateDto
        {
            Title = "Film",
            Year = "2020",
            Duration = "90",
            GenreIds = [2, 2],
            ActorIds = [3, 3],
            Reviews = [new ReviewCreateDto { Rating = 5, ReviewerName = "Alex", Comment = "Great" }],
            Details = new DetailsDto { Budget = "100", Synopsis = "Story", Language = "English" },
        };

        var result = await new MovieService(uow).CreateMovieAsync(dto);

        Assert.Equal(new[] { 2 }, uow.GenreRepository.RequestedIds);
        Assert.Equal(new[] { 3 }, uow.ActorRepository.RequestedIds);
        Assert.NotNull(uow.MovieRepository.Added);
        var added = uow.MovieRepository.Added;
        Assert.Equal(("Film", "2020", "90"), (added.Title, added.Year, added.Duration));
        Assert.Equal(2, Assert.Single(added.Genres).Id);
        Assert.Equal(3, Assert.Single(added.MovieActors).ActorId);
        Assert.Equal("Alex", Assert.Single(added.Reviews).ReviewerName);
        Assert.NotNull(added.Details);
        Assert.Equal("Story", added.Details.Synopsis);
        Assert.Equal("Film", result.Title);
        Assert.Equal("Drama", Assert.Single(result.Genres).GenreName);
        Assert.Equal(1, uow.SaveCount);
    }

    [Fact]
    public async Task DeleteMovie_RemovesTrackedMovieAndSaves()
    {
        var uow = new ServiceTestUnitOfWork();
        var movie = new Movie { Id = 7 };
        uow.MovieRepository.Single = movie;

        Assert.True(await new MovieService(uow).DeleteMovieAsync(7));
        Assert.True(uow.MovieRepository.TrackChanges);
        Assert.Same(movie, uow.MovieRepository.Removed);
        Assert.Equal(1, uow.SaveCount);
    }

    [Fact]
    public async Task DeleteMovie_MissingDoesNotSave()
    {
        var uow = new ServiceTestUnitOfWork();
        Assert.False(await new MovieService(uow).DeleteMovieAsync(99));
        Assert.Null(uow.MovieRepository.Removed);
        Assert.Equal(0, uow.SaveCount);
    }

    [Fact]
    public async Task GetMovie_MapsRequestedRelationsAndHandlesMissing()
    {
        var uow = new ServiceTestUnitOfWork();
        uow.MovieRepository.Single = new Movie { Id = 7, Title = "Film", Genres = [new Genre { Id = 2, GenreName = "Drama" }] };
        var include = new MovieIncludeOptions { ShowGenre = true };
        var service = new MovieService(uow);

        var result = await service.GetMovieAsync(7, include);

        Assert.NotNull(result);
        Assert.Equal("Film", result.Title);
        Assert.Equal("Drama", Assert.Single(result.Genres!).GenreName);
        Assert.Null(result.Reviews);
        Assert.False(uow.MovieRepository.TrackChanges);
        Assert.Same(include, uow.MovieRepository.Include);
        uow.MovieRepository.Single = null;
        Assert.Null(await service.GetMovieAsync(99, include));
    }

    [Fact]
    public async Task GetMovieDetails_RequestsAllRelationsAndHandlesMissing()
    {
        var uow = new ServiceTestUnitOfWork();
        uow.MovieRepository.Single = new Movie { Id = 7, Title = "Film", Reviews = [new Review { Rating = 5, ReviewerName = "Alex", Comment = "Great" }] };
        var service = new MovieService(uow);

        var result = await service.GetMovieDetailsAsync(7);

        Assert.NotNull(result);
        Assert.True(uow.MovieRepository.Include!.ShowAll);
        Assert.False(uow.MovieRepository.TrackChanges);
        Assert.Equal(5, Assert.Single(result.Reviews!).Rating);
        uow.MovieRepository.Single = null;
        Assert.Null(await service.GetMovieDetailsAsync(99));
    }

    [Fact]
    public async Task MovieLists_MapRequestedRelationsAndKeepPagingMetadata()
    {
        var movie = new Movie { Id = 7, Title = "Film", Genres = [new Genre { Id = 2, GenreName = "Drama" }] };
        var uow = new ServiceTestUnitOfWork();
        uow.MovieRepository.Items = [movie];
        uow.MovieRepository.Page = new PagedResult<Movie> { Items = [movie], TotalItems = 11, CurrentPage = 2, PageSize = 5, TotalPages = 3 };
        var filter = new MovieFilter { Genre = "Drama" };
        var include = new MovieIncludeOptions { ShowAll = true };
        var paging = new PagingParameters { Page = 2, PageSize = 5 };
        var service = new MovieService(uow);

        var all = await service.GetMoviesAsync(filter, include);
        var page = await service.GetMoviesPagedAsync(filter, include, paging);

        Assert.Equal("Drama", Assert.Single(Assert.Single(all).Genres!).GenreName);
        Assert.Equal("Drama", Assert.Single(Assert.Single(page.Items).Genres!).GenreName);
        Assert.Equal((11, 2, 5, 3), (page.TotalItems, page.CurrentPage, page.PageSize, page.TotalPages));
        Assert.Same(filter, uow.MovieRepository.Filter);
        Assert.Same(include, uow.MovieRepository.Include);
        Assert.Same(paging, uow.MovieRepository.Paging);
    }
}
