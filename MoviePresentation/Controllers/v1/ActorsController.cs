using Asp.Versioning;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using MovieCore.DTOs.Create;
using MovieCore.DTOs.Read;
using MovieCore.DTOs.Update;
using MovieServiceContracts;

namespace MovieApi.Controllers.v1
{
    /// <summary>Provides version 1 endpoints for managing actors.</summary>
    /// <param name="iServiceManager">The service manager used to access actor services.</param>
    [ApiController]
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/[controller]")]
    public class ActorsController(IServiceManager iServiceManager) : ControllerBase
    {
        private readonly IServiceManager _serviceManager = iServiceManager;

        /// <summary>Gets all actors.</summary>
        /// <param name="includeMovies">Whether to include each actor's movies.</param>
        /// <returns>The list of actors.</returns>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<ActorDetailedDto>>> GetActor(
            [FromQuery] bool includeMovies = false
        )
        {
            var actors = await _serviceManager.Actors.GetActorsAsync(includeMovies);

            return Ok(actors);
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

            if (actor is null)
            {
                return Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Resource not found",
                    detail: "Actor not found."
                );
            }

            return Ok(actor);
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
