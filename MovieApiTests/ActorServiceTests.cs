using MovieCore.DTOs.Create;
using MovieCore.DTOs.Query;
using MovieCore.DTOs.Update;
using MovieCore.Models;
using MovieServices.Actors;

namespace MovieApiTests;

public class ActorServiceTests
{
    [Fact]
    public async Task CreateActor_AddsAndSavesActorAndReturnsMappedData()
    {
        var uow = new ServiceTestUnitOfWork();
        var service = new ActorService(uow);

        var result = await service.CreateActorAsync(new ActorCreateDto { Name = "Alice", BirthYear = "1980" });

        Assert.NotNull(uow.ActorRepository.Added);
        Assert.Equal("Alice", uow.ActorRepository.Added.Name);
        Assert.Equal("1980", uow.ActorRepository.Added.BirthYear);
        Assert.Equal("Alice", result.Name);
        Assert.Equal("1980", result.BirthYear);
        Assert.Equal(1, uow.SaveCount);
    }

    [Fact]
    public async Task UpdateActor_ChangesTrackedActorAndSaves()
    {
        var uow = new ServiceTestUnitOfWork();
        var actor = new Actor { Id = 7, Name = "Before", BirthYear = "1980" };
        uow.ActorRepository.Single = actor;

        var updated = await new ActorService(uow).UpdateActorAsync(7, new ActorUpdateDto { Name = "After", BirthYear = "1990" });

        Assert.True(updated);
        Assert.Equal(7, uow.ActorRepository.RequestedId);
        Assert.True(uow.ActorRepository.TrackChanges);
        Assert.Equal("After", actor.Name);
        Assert.Equal("1990", actor.BirthYear);
        Assert.Equal(1, uow.SaveCount);
    }

    [Fact]
    public async Task UpdateAndDelete_MissingActorDoNotSave()
    {
        var uow = new ServiceTestUnitOfWork();
        var service = new ActorService(uow);

        Assert.False(await service.UpdateActorAsync(8, new ActorUpdateDto()));
        Assert.False(await service.DeleteActorAsync(8));
        Assert.Null(uow.ActorRepository.Removed);
        Assert.Equal(0, uow.SaveCount);
    }

    [Fact]
    public async Task DeleteActor_RemovesTrackedActorAndSaves()
    {
        var uow = new ServiceTestUnitOfWork();
        var actor = new Actor { Id = 9 };
        uow.ActorRepository.Single = actor;

        Assert.True(await new ActorService(uow).DeleteActorAsync(9));
        Assert.True(uow.ActorRepository.TrackChanges);
        Assert.Same(actor, uow.ActorRepository.Removed);
        Assert.Equal(1, uow.SaveCount);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Reads_RespectIncludeMoviesAndMapPaging(bool includeMovies)
    {
        var movie = new Movie { Id = 13, Title = "Film", ReleaseDate = new DateOnly(2020, 1, 1), Duration = "90" };
        var actor = new Actor { Id = 7, Name = "Alice", BirthYear = "1980" };
        actor.MovieActors.Add(new MovieActor { Movie = movie, Actor = actor });
        var uow = new ServiceTestUnitOfWork();
        uow.ActorRepository.Single = actor;
        uow.ActorRepository.Items = [actor];
        uow.ActorRepository.Page = new PagedResult<Actor> { Items = [actor], TotalItems = 11, CurrentPage = 2, PageSize = 5, TotalPages = 3 };
        var service = new ActorService(uow);
        var paging = new PagingParameters { Page = 2, PageSize = 5 };

        var single = await service.GetActorAsync(7, includeMovies);
        var all = await service.GetActorsAsync(includeMovies);
        var page = await service.GetActorsPagedAsync(includeMovies, paging);

        Assert.NotNull(single);
        Assert.False(uow.ActorRepository.TrackChanges);
        Assert.Equal(includeMovies, uow.ActorRepository.IncludeMovies);
        Assert.Equal("Alice", single.Name);
        Assert.Equal(7, Assert.Single(all).Id);
        Assert.Equal(7, Assert.Single(page.Items).Id);
        Assert.Equal((11, 2, 5, 3), (page.TotalItems, page.CurrentPage, page.PageSize, page.TotalPages));
        Assert.Same(paging, uow.ActorRepository.Paging);
        if (includeMovies)
        {
            Assert.Equal(13, Assert.Single(single.Movies!).Id);
            Assert.Equal(13, Assert.Single(page.Items[0].Movies!).Id);
        }
        else
        {
            Assert.Null(single.Movies);
            Assert.Null(page.Items[0].Movies);
        }
    }

    [Fact]
    public async Task GetActor_MissingReturnsNull()
    {
        var uow = new ServiceTestUnitOfWork();
        Assert.Null(await new ActorService(uow).GetActorAsync(99, false));
        Assert.Equal(99, uow.ActorRepository.RequestedId);
    }

    [Fact]
    public async Task SaveFailure_IsNotReportedAsSuccess()
    {
        var uow = new ServiceTestUnitOfWork { SaveException = new InvalidOperationException("save failed") };
        uow.ActorRepository.Single = new Actor { Id = 2 };
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => new ActorService(uow).DeleteActorAsync(2));
        Assert.Equal("save failed", error.Message);
        Assert.Equal(1, uow.SaveCount);
    }
}
