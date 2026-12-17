using MovieCore.DTOs.Create;
using MovieCore.DTOs.Query;
using MovieCore.Models;
using MovieServiceContracts.Results;
using MovieServices.Genres;

namespace MovieApiTests;

public class GenreServiceTests
{
    [Fact]
    public async Task CreateGenre_TrimsNameAddsGenreAndSaves()
    {
        var uow = new ServiceTestUnitOfWork();
        var service = new GenreService(uow);

        var result = await service.CreateGenreAsync(new GenreCreateDto { GenreName = "  Drama  " });

        Assert.True(result.IsSuccess);
        Assert.Null(result.Error);
        Assert.Equal("Drama", result.Value?.GenreName);
        Assert.Equal("Drama", uow.GenreRepository.Added?.GenreName);
        Assert.Equal(1, uow.SaveCount);
    }

    [Fact]
    public async Task CreateGenre_EmptyNameReturnsValidationErrorWithoutSaving()
    {
        var uow = new ServiceTestUnitOfWork();
        var service = new GenreService(uow);

        var result = await service.CreateGenreAsync(new GenreCreateDto { GenreName = "   " });

        Assert.False(result.IsSuccess);
        Assert.Equal(ServiceErrorType.Validation, result.Error?.Type);
        Assert.Null(uow.GenreRepository.Added);
        Assert.Equal(0, uow.SaveCount);
    }

    [Fact]
    public async Task CreateGenre_DuplicateNameReturnsValidationErrorWithoutSaving()
    {
        var uow = new ServiceTestUnitOfWork();
        uow.GenreRepository.Items = [new Genre { Id = 1, GenreName = "Drama" }];
        var service = new GenreService(uow);

        var result = await service.CreateGenreAsync(new GenreCreateDto { GenreName = " drama " });

        Assert.False(result.IsSuccess);
        Assert.Equal(ServiceErrorType.Validation, result.Error?.Type);
        Assert.Null(uow.GenreRepository.Added);
        Assert.Equal(0, uow.SaveCount);
    }

    [Fact]
    public async Task UpdateGenre_TrimsNameUpdatesTrackedGenreAndSaves()
    {
        var uow = new ServiceTestUnitOfWork();
        var genre = new Genre { Id = 3, GenreName = "Drama" };
        uow.GenreRepository.Single = genre;

        var result = await new GenreService(uow).UpdateGenreAsync(3, new GenreCreateDto { GenreName = "  Comedy  " });

        Assert.True(result.IsSuccess);
        Assert.True(result.Value);
        Assert.Null(result.Error);
        Assert.Equal(3, uow.GenreRepository.RequestedId);
        Assert.True(uow.GenreRepository.TrackChanges);
        Assert.Equal("Comedy", genre.GenreName);
        Assert.Equal(1, uow.SaveCount);
    }

    [Fact]
    public async Task UpdateGenre_UnchangedNameDoesNotConflictWithSameGenre()
    {
        var uow = new ServiceTestUnitOfWork();
        var genre = new Genre { Id = 3, GenreName = "Drama" };
        uow.GenreRepository.Single = genre;
        uow.GenreRepository.Items = [genre];

        var result = await new GenreService(uow).UpdateGenreAsync(3, new GenreCreateDto { GenreName = "Drama" });

        Assert.True(result.IsSuccess);
        Assert.True(result.Value);
        Assert.Null(result.Error);
        Assert.Equal("Drama", genre.GenreName);
        Assert.Equal(1, uow.SaveCount);
    }

    [Fact]
    public async Task UpdateGenre_MissingReturnsNotFoundWithoutSaving()
    {
        var uow = new ServiceTestUnitOfWork();

        var result = await new GenreService(uow).UpdateGenreAsync(30, new GenreCreateDto { GenreName = "Drama" });

        Assert.False(result.IsSuccess);
        Assert.Equal(ServiceErrorType.NotFound, result.Error?.Type);
        Assert.Equal(30, uow.GenreRepository.RequestedId);
        Assert.Equal(0, uow.SaveCount);
    }

    [Fact]
    public async Task UpdateGenre_EmptyNameReturnsValidationErrorWithoutChangingOrSaving()
    {
        var uow = new ServiceTestUnitOfWork();
        var genre = new Genre { Id = 3, GenreName = "Drama" };
        uow.GenreRepository.Single = genre;

        var result = await new GenreService(uow).UpdateGenreAsync(3, new GenreCreateDto { GenreName = "   " });

        Assert.False(result.IsSuccess);
        Assert.Equal(ServiceErrorType.Validation, result.Error?.Type);
        Assert.Equal("Drama", genre.GenreName);
        Assert.Equal(0, uow.SaveCount);
    }

    [Fact]
    public async Task UpdateGenre_OtherGenresNameReturnsValidationErrorWithoutChangingOrSaving()
    {
        var uow = new ServiceTestUnitOfWork();
        var genre = new Genre { Id = 3, GenreName = "Drama" };
        uow.GenreRepository.Single = genre;
        uow.GenreRepository.Items = [genre, new Genre { Id = 4, GenreName = "Comedy" }];

        var result = await new GenreService(uow).UpdateGenreAsync(3, new GenreCreateDto { GenreName = " comedy " });

        Assert.False(result.IsSuccess);
        Assert.Equal(ServiceErrorType.Validation, result.Error?.Type);
        Assert.Equal("Drama", genre.GenreName);
        Assert.Equal(0, uow.SaveCount);
    }

    [Fact]
    public async Task DeleteGenre_RemovesTrackedGenreAndSaves()
    {
        var uow = new ServiceTestUnitOfWork();
        var genre = new Genre { Id = 3, GenreName = "Drama" };
        uow.GenreRepository.Single = genre;

        var deleted = await new GenreService(uow).DeleteGenreAsync(3);

        Assert.True(deleted.IsSuccess);
        Assert.True(deleted.Value);
        Assert.Null(deleted.Error);
        Assert.Equal(3, uow.GenreRepository.RequestedId);
        Assert.True(uow.GenreRepository.TrackChanges);
        Assert.Same(genre, uow.GenreRepository.Removed);
        Assert.Equal(1, uow.SaveCount);
    }

    [Fact]
    public async Task DeleteGenre_MissingDoesNotSave()
    {
        var uow = new ServiceTestUnitOfWork();
        var result = await new GenreService(uow).DeleteGenreAsync(30);

        Assert.False(result.IsSuccess);
        Assert.Equal(MovieServiceContracts.Results.ServiceErrorType.NotFound, result.Error?.Type);
        Assert.Null(uow.GenreRepository.Removed);
        Assert.Equal(0, uow.SaveCount);
    }

    [Fact]
    public async Task Reads_MapGenreAndPagingMetadata()
    {
        var uow = new ServiceTestUnitOfWork();
        var genre = new Genre { Id = 3, GenreName = "Drama" };
        uow.GenreRepository.Single = genre;
        uow.GenreRepository.Items = [genre];
        uow.GenreRepository.Page = new PagedResult<Genre> { Items = [genre], TotalItems = 11, CurrentPage = 2, PageSize = 5, TotalPages = 3 };
        var service = new GenreService(uow);
        var paging = new PagingParameters { Page = 2, PageSize = 5 };

        var single = await service.GetGenreAsync(3);
        var all = await service.GetGenresAsync();
        var page = await service.GetGenresPagedAsync(paging);

        Assert.NotNull(single);
        Assert.False(uow.GenreRepository.TrackChanges);
        Assert.Equal((3, "Drama"), (single.Id, single.GenreName));
        Assert.Equal(3, Assert.Single(all).Id);
        Assert.Equal("Drama", Assert.Single(page.Items).GenreName);
        Assert.Equal((11, 2, 5, 3), (page.TotalItems, page.CurrentPage, page.PageSize, page.TotalPages));
        Assert.Same(paging, uow.GenreRepository.Paging);
    }

    [Fact]
    public async Task GetGenre_MissingReturnsNull()
    {
        var uow = new ServiceTestUnitOfWork();
        Assert.Null(await new GenreService(uow).GetGenreAsync(99));
        Assert.Equal(99, uow.GenreRepository.RequestedId);
    }
}
