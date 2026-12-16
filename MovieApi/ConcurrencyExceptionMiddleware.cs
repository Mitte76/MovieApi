using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MovieApi
{
    /// <summary>
    /// Returns a conflict response for unhandled database concurrency conflicts.
    /// </summary>
    public class ConcurrencyExceptionMiddleware(RequestDelegate next, ILogger<ConcurrencyExceptionMiddleware> logger)
    {
        /// <summary>
        /// Invokes the next middleware and handles concurrency conflicts before a response has started.
        /// </summary>
        /// <param name="context">The current HTTP context.</param>
        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await next(context);
            }
            catch (DbUpdateConcurrencyException exception) when (!context.Response.HasStarted)
            {
                logger.LogWarning(exception, "A database concurrency conflict occurred.");
                context.Response.StatusCode = StatusCodes.Status409Conflict;
                await context.Response.WriteAsJsonAsync(
                    new ProblemDetails
                    {
                        Status = StatusCodes.Status409Conflict,
                        Title = "Concurrency conflict",
                        Detail = "The data changed or was removed while the request was being processed. Try again.",
                    },
                    options: null,
                    contentType: "application/problem+json",
                    cancellationToken: context.RequestAborted
                );
            }
        }
    }
}
