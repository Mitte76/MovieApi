using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MovieCore.DomainContracts;
using MovieCore.DTOs.Create;
using MovieCore.Models;

namespace MovieApiTests;

public class ConcurrencyHttpTests
{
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
