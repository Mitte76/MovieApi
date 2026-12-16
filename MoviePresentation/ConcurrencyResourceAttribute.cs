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
                executed.Result = new NotFoundResult();
            }
        }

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
