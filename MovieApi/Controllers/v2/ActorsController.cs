using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MovieApi.Mapping;
using MovieCore.DomainContracts;
using MovieCore.DTOs.Create;
using MovieCore.DTOs.Query;
using MovieCore.DTOs.Read;
using MovieCore.DTOs.Update;
using MovieCore.Models;

namespace MovieApi.Controllers.v2
{
    [ApiController]
    [ApiVersion("2.0")]
    [Route("api/v{version:apiVersion}/[controller]")]
    public class ActorsController(IUnitOfWork unitOfWork) : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork = unitOfWork;

        //GET: api/Actor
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

        // GET: api/Actor/5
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

        // PUT: api/Actor/5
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

        // POST: api/Actor
        [HttpPost]
        public async Task<ActionResult<ActorDto>> PostActor(ActorCreateDto dto)
        {
            var actor = new Actor { Name = dto.Name, BirthYear = dto.BirthYear };

            _unitOfWork.Actors.Add(actor);
            await _unitOfWork.CompleteAsync();

            var actorDto = DtoMapper.ActorToDto(actor);
            return CreatedAtAction(nameof(GetActor), new { id = actor.Id }, actorDto);
        }

        // DELETE: api/Actor/5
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
