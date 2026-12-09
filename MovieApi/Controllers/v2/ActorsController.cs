using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MovieServices.Mapping;
using MovieCore.DomainContracts;
using MovieCore.DTOs.Create;
using MovieCore.DTOs.Query;
using MovieCore.DTOs.Read;
using MovieCore.DTOs.Update;
using MovieCore.Models;

namespace MovieApi.Controllers.v2
{
    /// <summary>Provides version 2 endpoints for managing actors.</summary>
    /// <param name="unitOfWork">The unit of work used to access actors.</param>
    [ApiController]
    [ApiVersion("2.0")]
    [Route("api/v{version:apiVersion}/[controller]")]
    public class ActorsController(IUnitOfWork unitOfWork) : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork = unitOfWork;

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
            var actors = await _unitOfWork.Actors.GetAllPagedAsync(includeMovies, paging);

            return new PagedResult<ActorDetailedDto>
            {
                TotalItems = actors.TotalItems,
                CurrentPage = actors.CurrentPage,
                PageSize = actors.PageSize,
                TotalPages = actors.TotalPages,
                Items = actors
                    .Items.Select(actor => DtoMapper.ActorToDetailedDto(actor, includeMovies))
                    .ToList(),
            };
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
            var actor = await _unitOfWork.Actors.GetActorAsync(id, false, includeMovies);

            if (actor == null)
            {
                return NotFound();
            }
            return DtoMapper.ActorToDetailedDto(actor, includeMovies);
        }

        /// <summary>Updates an actor.</summary>
        /// <param name="id">The actor ID.</param>
        /// <param name="dto">The updated actor data.</param>
        /// <returns>No content, a not-found response, or a validation error.</returns>
        [HttpPut("{id}")]
        public async Task<IActionResult> PutActor(int id, ActorUpdateDto dto)
        {
            var actor = await _unitOfWork.Actors.GetActorAsync(id, true);

            if (actor is null)
            {
                return NotFound();
            }

            actor.Name = dto.Name;
            actor.BirthYear = dto.BirthYear;

            try
            {
                await _unitOfWork.CompleteAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await _unitOfWork.Actors.AnyAsync(id))
                {
                    return NotFound();
                }

                throw;
            }

            return NoContent();
        }

        /// <summary>Creates an actor.</summary>
        /// <param name="dto">The actor data.</param>
        /// <returns>The created actor, or a validation error.</returns>
        [HttpPost]
        public async Task<ActionResult<ActorDto>> PostActor(ActorCreateDto dto)
        {
            var actor = new Actor { Name = dto.Name, BirthYear = dto.BirthYear };

            _unitOfWork.Actors.Add(actor);
            await _unitOfWork.CompleteAsync();

            var actorDto = DtoMapper.ActorToDto(actor);
            return CreatedAtAction(nameof(GetActor), new { id = actor.Id }, actorDto);
        }

        /// <summary>Deletes an actor by ID.</summary>
        /// <param name="id">The actor ID.</param>
        /// <returns>No content, or a not-found response.</returns>
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteActor(int id)
        {
            var actor = await _unitOfWork.Actors.GetActorAsync(id, true);
            if (actor == null)
            {
                return NotFound();
            }
            _unitOfWork.Actors.Remove(actor);

            try
            {
                await _unitOfWork.CompleteAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await _unitOfWork.Actors.AnyAsync(id))
                {
                    return NotFound();
                }

                throw;
            }

            return NoContent();
        }
    }
}
