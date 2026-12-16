using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MovieCore.DomainContracts;
using MovieCore.DTOs.Query;

namespace MovieApi
{
    /// <summary>Identifies the resource to check after a concurrency conflict.</summary>
    public enum ConcurrencyResource
    {
        /// <summary>A movie.</summary>
        Movie,
        /// <summary>An actor.</summary>
        Actor,
        /// <summary>A genre.</summary>
        Genre,
        /// <summary>A review.</summary>
        Review,
        /// <summary>A movie-actor association.</summary>
        MovieActor,
    }

    /// <summary>Returns not found when the requested resource disappears during a write.</summary>
    /// <param name="resource">The resource addressed by the action.</param>
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class ConcurrencyResourceAttribute(ConcurrencyResource resource) : Attribute, IAsyncActionFilter
    {
        /// <inheritdoc />
        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var executed = await next();
            if (executed.Exception is not DbUpdateConcurrencyException || executed.ExceptionHandled)
            {
                return;
            }

            var unitOfWork = context.HttpContext.RequestServices.GetRequiredService<IUnitOfWork>();
            var values = context.RouteData.Values;
            var idName = resource == ConcurrencyResource.MovieActor ? "movieId" : "id";
            if (!int.TryParse(values[idName]?.ToString(), out var id))
            {
                return;
            }

            var exists = resource switch
            {
                ConcurrencyResource.Actor => await unitOfWork.Actors.AnyAsync(id),
                ConcurrencyResource.Movie => await unitOfWork.Movies.AnyAsync(id),
                ConcurrencyResource.Review => await unitOfWork.Reviews.AnyAsync(id),
                ConcurrencyResource.Genre => await unitOfWork.Genres.GetSingleGenreAsync(id, false) is not null,
                ConcurrencyResource.MovieActor => await MovieActorExistsAsync(unitOfWork, id, values["actorId"]?.ToString()),
                _ => throw new InvalidOperationException($"Unsupported concurrency resource: {resource}."),
            };

            if (!exists)
            {
                executed.ExceptionHandled = true;
                executed.Result = new ObjectResult(
                    new ProblemDetails
                    {
                        Status = StatusCodes.Status404NotFound,
                        Title = "Resource not found",
                        Detail = GetNotFoundDetail(resource, id),
                    }
                )
                {
                    StatusCode = StatusCodes.Status404NotFound,
                };
            }
        }

        private static string GetNotFoundDetail(ConcurrencyResource resource, int id) =>
            resource switch
            {
                ConcurrencyResource.Actor => $"Actor {id} no longer exists.",
                ConcurrencyResource.Movie => $"Movie {id} no longer exists.",
                ConcurrencyResource.Genre => $"Genre {id} no longer exists.",
                ConcurrencyResource.Review => $"Review {id} no longer exists.",
                ConcurrencyResource.MovieActor => "The movie-actor association no longer exists.",
                _ => throw new InvalidOperationException($"Unsupported concurrency resource: {resource}."),
            };

        private static async Task<bool> MovieActorExistsAsync(
            IUnitOfWork unitOfWork,
            int movieId,
            string? actorIdValue
        )
        {
            if (!int.TryParse(actorIdValue, out var actorId))
            {
                throw new InvalidOperationException("The movie-actor route is missing its actor ID.");
            }

            var movie = await unitOfWork.Movies.GetSingleAsync(
                movieId, new MovieIncludeOptions { ShowActors = true }, false
            );
            return movie?.MovieActors.Any(actor => actor.ActorId == actorId) == true;
        }
    }
}
