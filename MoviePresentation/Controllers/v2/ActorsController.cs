using Asp.Versioning;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using MovieCore.DTOs.Create;
using MovieCore.DTOs.Query;
using MovieCore.DTOs.Read;
using MovieCore.DTOs.Update;
using MovieServiceContracts;

namespace MovieApi.Controllers.v2
{
    /// <summary>Provides version 2 endpoints for managing actors.</summary>
    /// <param name="serviceManager">The service manager used to access actor services.</param>
    [ApiController]
    [ApiVersion("2.0")]
    [Route("api/v{version:apiVersion}/[controller]")]
    public class ActorsController(IServiceManager serviceManager) : ControllerBase
    {
        private readonly IServiceManager _serviceManager = serviceManager;

        /// <summary>Gets a page of actors.</summary>
        /// <param name="paging">The requested page and page size.</param>
        /// <param name="includeMovies">Whether to include each actor's movies.</param>
        /// <returns>The actors and paging metadata.</returns>
        [HttpGet]
        public async Task<ActionResult<PagedResult<ActorDetailedDto>>> GetActor(
            [FromQuery] PagingParameters paging,
            [FromQuery] bool includeMovies = false
        )
        {
            return await _serviceManager.Actors.GetActorsPagedAsync(includeMovies, paging);
        }

        /// <summary>Gets an actor by ID.</summary>
        /// <param name="id">The actor ID.</param>
        /// <param name="includeMovies">Whether to include the actor's movies.</param>
        /// <returns>The actor, or a not-found response.</returns>
        [HttpGet("{id}")]
        public async Task<ActionResult<ActorDetailedDto>> GetActor(
            int id,
            [FromQuery] bool includeMovies = false
        )
        {
            var actor = await _serviceManager.Actors.GetActorAsync(id, includeMovies);
            return actor is null
                ? Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Resource not found",
                    detail: "Actor not found."
                )
                : Ok(actor);
        }

        /// <summary>Updates an actor.</summary>
        /// <param name="id">The actor ID.</param>
        /// <param name="dto">The updated actor data.</param>
        /// <returns>No content, a not-found response, or a validation error.</returns>
        [HttpPut("{id}")]
        [ConcurrencyResource(ConcurrencyResource.Actor)]
        public async Task<IActionResult> PutActor(int id, ActorUpdateDto dto)
        {
            var updated = await _serviceManager.Actors.UpdateActorAsync(id, dto);
            return updated
                ? NoContent()
                : Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Resource not found",
                    detail: "Actor not found."
                );
        }

        /// <summary>Creates an actor.</summary>
        /// <param name="dto">The actor data.</param>
        /// <returns>The created actor, or a validation error.</returns>
        [HttpPost]
        public async Task<ActionResult<ActorDto>> PostActor(ActorCreateDto dto)
        {
            var actorDto = await _serviceManager.Actors.CreateActorAsync(dto);
            return CreatedAtAction(nameof(GetActor), new { id = actorDto.Id }, actorDto);
        }

        /// <summary>Deletes an actor by ID.</summary>
        /// <param name="id">The actor ID.</param>
        /// <returns>No content, or a not-found response.</returns>
        [HttpDelete("{id}")]
        [ConcurrencyResource(ConcurrencyResource.Actor)]
        public async Task<IActionResult> DeleteActor(int id)
        {
            var deleted = await _serviceManager.Actors.DeleteActorAsync(id);
            return deleted
                ? NoContent()
                : Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Resource not found",
                    detail: "Actor not found."
                );
        }
    }
}
