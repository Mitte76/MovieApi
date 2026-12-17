using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MovieCore.DomainContracts;
using MovieCore.DTOs.Create;
using MovieCore.DTOs.Update;
using MovieCore.Models;

namespace MovieApiTests;

public class ConcurrencyHttpTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task UpdateMovieActor_WhenSaveConflicts_ChecksAssociation(bool exists)
    {
        var connectionString = TestDatabase.CreateConnectionString();
        var token = TestContext.Current.CancellationToken;
        var uow = new ServiceTestUnitOfWork { SaveException = new DbUpdateConcurrencyException("conflict") };
        uow.MovieRepository.Single = new Movie { Id = 3, MovieActors = [new MovieActor { MovieId = 3, ActorId = 4 }] };
        uow.MovieRepository.AssociationExistsAfterConflict = exists;

        try
        {
            await TestDatabase.CreateTestDatabaseAsync(connectionString);
            using var baseFactory = TestApiFactory.CreateFactory(connectionString);
            using var factory = baseFactory.WithWebHostBuilder(builder =>
                builder.ConfigureTestServices(services =>
                {
                    services.RemoveAll<IUnitOfWork>();
                    services.AddScoped<IUnitOfWork>(_ => uow);
                })
            );
            using var client = factory.CreateClient();

            foreach (var version in new[] { 1, 2 })
            {
                using var response = await client.PutAsJsonAsync(
                    $"/api/v{version}/movies/3/actors/4", new MovieActorUpdateDto { Role = "Lead" }, token
                );
                Assert.Equal(exists ? HttpStatusCode.Conflict : HttpStatusCode.NotFound, response.StatusCode);
            }
            Assert.Equal(2, uow.SaveCount);
        }
        finally
        {
            await TestDatabase.DeleteTestDatabaseAsync(connectionString);
        }
    }

    [Theory]
    [InlineData("actors", true)]
    [InlineData("actors", false)]
    [InlineData("genres", true)]
    [InlineData("genres", false)]
    [InlineData("movies", true)]
    [InlineData("movies", false)]
    [InlineData("reviews", true)]
    [InlineData("reviews", false)]
    public async Task Writes_ReturnNotFoundOnlyWhenResourceDisappears(string resource, bool exists)
    {
        var connectionString = TestDatabase.CreateConnectionString();
        var token = TestContext.Current.CancellationToken;
        var uow = new ServiceTestUnitOfWork { SaveException = new DbUpdateConcurrencyException("conflict") };
        uow.ActorRepository.Single = new Actor { Id = 3, Name = "Original", BirthYear = "1980" };
        uow.ActorRepository.Exists = exists;
        uow.GenreRepository.Single = new Genre { Id = 3, GenreName = "Original" };
        uow.GenreRepository.ExistsAfterConflict = exists;
        uow.MovieRepository.Single = new Movie { Id = 3, Title = "Original", ReleaseDate = new DateOnly(2020, 1, 1), Duration = "90" };
        uow.MovieRepository.Exists = resource == "reviews" || exists;
        uow.ReviewRepository.Single = new Review { Id = 3, MovieId = 3, Rating = 3, ReviewerName = "Name", Comment = "Text" };
        uow.ReviewRepository.Exists = exists;

        try
        {
            await TestDatabase.CreateTestDatabaseAsync(connectionString);
            using var baseFactory = TestApiFactory.CreateFactory(connectionString);
            using var factory = baseFactory.WithWebHostBuilder(builder =>
                builder.ConfigureTestServices(services =>
                {
                    services.RemoveAll<IUnitOfWork>();
                    services.AddScoped<IUnitOfWork>(_ => uow);
                })
            );
            using var client = factory.CreateClient();

            foreach (var version in new[] { 1, 2 })
            {
                var path = $"/api/v{version}/{resource}/3";
                using var update = resource switch
                {
                    "actors" => await client.PutAsJsonAsync(path, new ActorUpdateDto { Name = "Updated", BirthYear = "1981" }, token),
                    "genres" => await client.PutAsJsonAsync(path, new GenreCreateDto { GenreName = "Updated" }, token),
                    "movies" => await client.PutAsJsonAsync(path, new UpdateMovieDto { Title = "Updated", ReleaseDate = new DateOnly(2021, 1, 1), Duration = "100" }, token),
                    "reviews" => await client.PutAsJsonAsync(path, new ReviewUpdateDto { Rating = 4, ReviewerName = "Name", Comment = "Updated" }, token),
                    _ => throw new InvalidOperationException("Unknown resource."),
                };
                Assert.Equal(exists ? HttpStatusCode.Conflict : HttpStatusCode.NotFound, update.StatusCode);
                if (!exists)
                {
                    await AssertNotFoundProblemDetailsAsync(update, resource, token);
                }

                using var delete = await client.DeleteAsync(path, token);
                Assert.Equal(exists ? HttpStatusCode.Conflict : HttpStatusCode.NotFound, delete.StatusCode);
                if (!exists)
                {
                    await AssertNotFoundProblemDetailsAsync(delete, resource, token);
                }
            }
            Assert.Equal(4, uow.SaveCount);
        }
        finally
        {
            await TestDatabase.DeleteTestDatabaseAsync(connectionString);
        }
    }

    private static async Task AssertNotFoundProblemDetailsAsync(
        HttpResponseMessage response,
        string resource,
        CancellationToken token
    )
    {
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(token);
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.NotFound, problem.Status);
        Assert.Equal("Resource not found", problem.Title);
        Assert.Contains(resource[..^1], problem.Detail, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task ActorWrite_WhenSaveConflicts_UsesExistenceToChooseResponse(bool delete, bool exists)
    {
        var connectionString = TestDatabase.CreateConnectionString();
        var cancellationToken = TestContext.Current.CancellationToken;
        var unitOfWork = new ServiceTestUnitOfWork
        {
            SaveException = new DbUpdateConcurrencyException("Internal conflict details"),
        };
        unitOfWork.ActorRepository.Single = new Actor { Id = 3, Name = "Original", BirthYear = "1980" };
        unitOfWork.ActorRepository.Exists = exists;

        try
        {
            await TestDatabase.CreateTestDatabaseAsync(connectionString);
            using var baseFactory = TestApiFactory.CreateFactory(connectionString);
            using var factory = baseFactory.WithWebHostBuilder(builder =>
                builder.ConfigureTestServices(services =>
                {
                    services.RemoveAll<IUnitOfWork>();
                    services.AddScoped<IUnitOfWork>(_ => unitOfWork);
                })
            );
            using var client = factory.CreateClient();

            using var response = delete
                ? await client.DeleteAsync("/api/v1/actors/3", cancellationToken)
                : await client.PutAsJsonAsync(
                    "/api/v1/actors/3",
                    new ActorUpdateDto { Name = "Updated", BirthYear = "1981" },
                    cancellationToken
                );

            Assert.Equal(exists ? HttpStatusCode.Conflict : HttpStatusCode.NotFound, response.StatusCode);
            Assert.Equal(1, unitOfWork.SaveCount);
            if (exists)
            {
                var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(cancellationToken);
                Assert.NotNull(problem);
                Assert.Equal((int)HttpStatusCode.Conflict, problem.Status);
            }
        }
        finally
        {
            await TestDatabase.DeleteTestDatabaseAsync(connectionString);
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task UpdateGenre_WhenSaveHasConcurrencyConflict_ReturnsProblemDetails(int version)
    {
        var connectionString = TestDatabase.CreateConnectionString();
        var cancellationToken = TestContext.Current.CancellationToken;
        var unitOfWork = new ServiceTestUnitOfWork
        {
            SaveException = new DbUpdateConcurrencyException("Internal conflict details"),
        };
        unitOfWork.GenreRepository.Single = new Genre { Id = 3, GenreName = "Original" };

        try
        {
            await TestDatabase.CreateTestDatabaseAsync(connectionString);
            using var baseFactory = TestApiFactory.CreateFactory(connectionString);
            using var factory = baseFactory.WithWebHostBuilder(builder =>
                builder.ConfigureTestServices(services =>
                {
                    services.RemoveAll<IUnitOfWork>();
                    services.AddScoped<IUnitOfWork>(_ => unitOfWork);
                })
            );
            using var client = factory.CreateClient();

            using var response = await client.PutAsJsonAsync(
                $"/api/v{version}/genres/3",
                new GenreCreateDto { GenreName = "Updated" },
                cancellationToken
            );

            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(cancellationToken);
            Assert.NotNull(problem);
            Assert.Equal((int)HttpStatusCode.Conflict, problem.Status);
            Assert.Equal("Concurrency conflict", problem.Title);
            Assert.Equal("The data changed or was removed while the request was being processed. Try again.", problem.Detail);
            Assert.Equal(1, unitOfWork.SaveCount);
        }
        finally
        {
            await TestDatabase.DeleteTestDatabaseAsync(connectionString);
        }
    }
}
