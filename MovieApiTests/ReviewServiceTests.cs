using MovieCore.DTOs.Create;
using MovieCore.DTOs.Query;
using MovieCore.DTOs.Update;
using MovieCore.Models;
using MovieServices.Reviews;

namespace MovieApiTests;

public class ReviewServiceTests
{
    [Fact]
    public async Task CreateReview_MapsAllFieldsAndSaves()
    {
        var uow = new ServiceTestUnitOfWork();
        uow.MovieRepository.Exists = true;
        var dto = new ReviewCreateDto { MovieId = 12, Rating = 4, ReviewerName = "Alex", Comment = "Good" };

        var result = await new ReviewsService(uow).CreateReviewAsync(dto);

        Assert.True(result.IsSuccess);
        Assert.NotNull(uow.ReviewRepository.Added);
        Assert.Equal(12, uow.ReviewRepository.Added.MovieId);
        Assert.Equal(4, result.Value!.Rating);
        Assert.Equal("Alex", result.Value.ReviewerName);
        Assert.Equal("Good", result.Value.Comment);
        Assert.Equal(1, uow.SaveCount);
    }

    [Fact]
    public async Task UpdateReview_ChangesTrackedReviewAndSaves()
    {
        var uow = new ServiceTestUnitOfWork();
        uow.MovieRepository.Exists = true;
        var review = new Review { Id = 4, MovieId = 2, Rating = 1, ReviewerName = "Old", Comment = "Old" };
        uow.ReviewRepository.Single = review;
        var dto = new ReviewUpdateDto { MovieId = 3, Rating = 5, ReviewerName = "New", Comment = "Great" };

        var updated = await new ReviewsService(uow).UpdateReviewAsync(4, dto);

        Assert.True(updated.IsSuccess);
        Assert.True(updated.Value);
        Assert.True(uow.ReviewRepository.TrackChanges);
        Assert.Equal(4, uow.ReviewRepository.RequestedId);
        Assert.Equal((3, 5, "New", "Great"), (review.MovieId, review.Rating, review.ReviewerName, review.Comment));
        Assert.Equal(1, uow.SaveCount);
    }

    [Fact]
    public async Task UpdateAndDelete_MissingReviewDoNotSave()
    {
        var uow = new ServiceTestUnitOfWork();
        var service = new ReviewsService(uow);

        Assert.False((await service.UpdateReviewAsync(99, new ReviewUpdateDto())).IsSuccess);
        Assert.False(await service.DeleteReviewAsync(99));
        Assert.Null(uow.ReviewRepository.Removed);
        Assert.Equal(0, uow.SaveCount);
    }

    [Fact]
    public async Task CreateAndUpdateReview_MissingMovieReturnNotFoundWithoutSaving()
    {
        var uow = new ServiceTestUnitOfWork();
        uow.MovieRepository.Exists = false;
        var service = new ReviewsService(uow);

        var created = await service.CreateReviewAsync(new ReviewCreateDto { MovieId = 12 });
        uow.ReviewRepository.Single = new Review { Id = 4 };
        var updated = await service.UpdateReviewAsync(4, new ReviewUpdateDto { MovieId = 12 });

        Assert.False(created.IsSuccess);
        Assert.Equal("Ingen film hittades med id 12.", created.Error!.Message);
        Assert.False(updated.IsSuccess);
        Assert.Equal("Ingen film hittades med id 12.", updated.Error!.Message);
        Assert.Null(uow.ReviewRepository.Added);
        Assert.Equal(0, uow.SaveCount);
    }

    [Fact]
    public async Task DeleteReview_RemovesTrackedReviewAndSaves()
    {
        var uow = new ServiceTestUnitOfWork();
        var review = new Review { Id = 4 };
        uow.ReviewRepository.Single = review;

        Assert.True(await new ReviewsService(uow).DeleteReviewAsync(4));
        Assert.True(uow.ReviewRepository.TrackChanges);
        Assert.Same(review, uow.ReviewRepository.Removed);
        Assert.Equal(1, uow.SaveCount);
    }

    [Fact]
    public async Task Reads_MapReviewAndPagingMetadata()
    {
        var uow = new ServiceTestUnitOfWork();
        var review = new Review { Id = 6, Rating = 4, ReviewerName = "Alex", Comment = "Good" };
        uow.ReviewRepository.Single = review;
        uow.ReviewRepository.Items = [review];
        uow.ReviewRepository.Page = new PagedResult<Review> { Items = [review], TotalItems = 11, CurrentPage = 2, PageSize = 5, TotalPages = 3 };
        var service = new ReviewsService(uow);
        var paging = new PagingParameters { Page = 2, PageSize = 5 };

        var single = await service.GetReviewAsync(6);
        var all = await service.GetReviewsAsync();
        var page = await service.GetReviewsPagedAsync(paging);

        Assert.NotNull(single);
        Assert.False(uow.ReviewRepository.TrackChanges);
        Assert.Equal((6, 4, "Alex", "Good"), (single.Id, single.Rating, single.ReviewerName, single.Comment));
        Assert.Equal(6, Assert.Single(all).Id);
        Assert.Equal(6, Assert.Single(page.Items).Id);
        Assert.Equal((11, 2, 5, 3), (page.TotalItems, page.CurrentPage, page.PageSize, page.TotalPages));
        Assert.Same(paging, uow.ReviewRepository.Paging);
    }

    [Fact]
    public async Task GetReview_MissingReturnsNull()
    {
        var uow = new ServiceTestUnitOfWork();
        Assert.Null(await new ReviewsService(uow).GetReviewAsync(99));
        Assert.Equal(99, uow.ReviewRepository.RequestedId);
    }
}
