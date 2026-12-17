using MovieCore.DTOs.Create;
using MovieCore.DTOs.Query;
using MovieCore.DTOs.Read;
using MovieCore.DTOs.Update;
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
            ReleaseDate = new DateOnly(2020, 1, 1),
            Duration = "90",
            GenreIds = [2, 2],
            ActorIds = [3, 3],
            Reviews = [new ReviewCreateDto { Rating = 5, ReviewerName = "Alex", Comment = "Great" }],
            Details = new DetailsDto { BudgetMin = 100, BudgetMax = 200, Synopsis = "Story", Language = "English" },
        };

        var result = await new MovieService(uow).CreateMovieAsync(dto);

        Assert.True(result.IsSuccess);
        Assert.Equal(new[] { 2 }, uow.GenreRepository.RequestedIds);
        Assert.Equal(new[] { 3 }, uow.ActorRepository.RequestedIds);
        Assert.NotNull(uow.MovieRepository.Added);
        var added = uow.MovieRepository.Added;
        Assert.Equal(("Film", new DateOnly(2020, 1, 1), "90"), (added.Title, added.ReleaseDate, added.Duration));
        Assert.Equal(new DateOnly(2020, 1, 1), result.Value!.ReleaseDate);
        Assert.Equal(2, Assert.Single(added.Genres).Id);
        Assert.Equal(3, Assert.Single(added.MovieActors).ActorId);
        Assert.Equal("Alex", Assert.Single(added.Reviews).ReviewerName);
        Assert.NotNull(added.Details);
        Assert.Equal("Story", added.Details.Synopsis);
        Assert.Equal("Film", result.Value!.Title);
        Assert.Equal("Drama", Assert.Single(result.Value.Genres).GenreName);
        Assert.Equal(1, uow.SaveCount);
    }

    [Fact]
    public async Task CreateMovie_MissingRelatedIdsReturnsFieldErrorsWithoutSaving()
    {
        var uow = new ServiceTestUnitOfWork();
        var dto = new MovieCreateDto { GenreIds = [2], ActorIds = [3] };

        var result = await new MovieService(uow).CreateMovieAsync(dto);

        Assert.False(result.IsSuccess);
        Assert.Collection(
            result.Errors,
            error => Assert.Equal(nameof(dto.GenreIds), error.PropertyName),
            error => Assert.Equal(nameof(dto.ActorIds), error.PropertyName)
        );
        Assert.Null(uow.MovieRepository.Added);
        Assert.Equal(0, uow.SaveCount);
    }

    [Fact]
    public async Task UpdateMovie_UpdatesRelationsAndDetailsAndSaves()
    {
        var previousAssociation = new MovieActor { MovieId = 7, ActorId = 2 };
        var retainedAssociation = new MovieActor { MovieId = 7, ActorId = 3 };
        var movie = new Movie
        {
            Id = 7,
            Title = "Old",
            ReleaseDate = new DateOnly(1990, 1, 1),
            Duration = "80",
            Genres = [new Genre { Id = 1, GenreName = "Old genre" }],
            MovieActors = [previousAssociation, retainedAssociation],
            Details = new MovieDetails { BudgetMin = 10, BudgetMax = 10, Synopsis = "Old synopsis", Language = "Old" },
        };
        var uow = new ServiceTestUnitOfWork();
        uow.MovieRepository.Single = movie;
        uow.GenreRepository.Items = [new Genre { Id = 5, GenreName = "Drama" }];
        uow.ActorRepository.Items = [new Actor { Id = 3, Name = "Alice" }, new Actor { Id = 4, Name = "Bob" }];
        var dto = new UpdateMovieDto
        {
            Title = "New",
            ReleaseDate = new DateOnly(2025, 1, 1),
            Duration = "100",
            GenreIds = [5],
            ActorIds = [3, 4],
            Details = new UpdateMovieDetailsDto { BudgetMin = 20, BudgetMax = 30, Synopsis = "New synopsis", Language = "English" },
        };

        var result = await new MovieService(uow).UpdateMovieAsync(7, dto);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value);
        Assert.Equal(7, uow.MovieRepository.RequestedUpdateId);
        Assert.Equal(("New", new DateOnly(2025, 1, 1), "100"), (movie.Title, movie.ReleaseDate, movie.Duration));
        Assert.Equal(5, Assert.Single(movie.Genres).Id);
        Assert.Same(previousAssociation, Assert.Single(uow.MovieRepository.RemovedMovieActors));
        Assert.Contains(movie.MovieActors, association => association.ActorId == 4);
        Assert.Equal((20L, 30L, "New synopsis", "English"), (movie.Details!.BudgetMin, movie.Details.BudgetMax, movie.Details.Synopsis, movie.Details.Language));
        Assert.Equal(1, uow.SaveCount);
    }

    [Fact]
    public async Task UpdateMovie_InvalidRelatedIdsDoNotChangeOrSaveMovie()
    {
        var movie = new Movie { Id = 7, Title = "Unchanged" };
        var uow = new ServiceTestUnitOfWork();
        uow.MovieRepository.Single = movie;
        var dto = new UpdateMovieDto { Title = "Changed", GenreIds = [2], ActorIds = [3] };

        var result = await new MovieService(uow).UpdateMovieAsync(7, dto);

        Assert.False(result.IsSuccess);
        Assert.Equal(2, result.Errors.Count);
        Assert.Equal("Unchanged", movie.Title);
        Assert.Equal(0, uow.SaveCount);
    }

    [Fact]
    public async Task AddActorToMovie_CreatesAssociationAndRejectsDuplicate()
    {
        var actor = new Actor { Id = 4, Name = "Alex" };
        var movie = new Movie { Id = 7 };
        var uow = new ServiceTestUnitOfWork();
        uow.MovieRepository.Single = movie;
        uow.ActorRepository.Single = actor;
        var service = new MovieService(uow);

        var added = await service.AddActorToMovieAsync(7, 4, "Lead");
        var duplicate = await service.AddActorToMovieAsync(7, 4, "Lead");

        Assert.True(added.IsSuccess);
        Assert.Equal("Alex", added.Value!.ActorName);
        Assert.Equal("Lead", added.Value.Role);
        Assert.Equal(1, movie.MovieActors.Count);
        Assert.False(duplicate.IsSuccess);
        Assert.Equal(MovieServiceContracts.Results.ServiceErrorType.Conflict, duplicate.Error!.Type);
        Assert.Equal(1, uow.SaveCount);
    }

    [Fact]
    public async Task UpdateMovieActorRole_MissingMovieOrAssociationReturnsNotFound()
    {
        var movie = new Movie { Id = 7 };
        var uow = new ServiceTestUnitOfWork();
        uow.MovieRepository.Single = movie;

        var missingAssociation = await new MovieService(uow).UpdateMovieActorRoleAsync(7, 4, "Lead");
        uow.MovieRepository.Single = null;
        var missingMovie = await new MovieService(uow).UpdateMovieActorRoleAsync(99, 4, "Lead");

        Assert.False(missingAssociation.IsSuccess);
        Assert.False(missingMovie.IsSuccess);
        Assert.Equal(0, uow.SaveCount);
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
