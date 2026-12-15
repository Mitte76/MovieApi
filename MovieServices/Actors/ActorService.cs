using MovieCore.DomainContracts;
using MovieCore.DTOs.Create;
using MovieCore.DTOs.Query;
using MovieCore.DTOs.Read;
using MovieCore.DTOs.Update;
using MovieCore.Models;
using MovieServiceContracts.Actors;
using MovieServices.Mapping;

namespace MovieServices.Actors
{
    /// <summary>
    /// Implements actor operations using the unit of work.
    /// </summary>
    /// <param name="unitOfWork">The unit of work used to access actors.</param>
    public class ActorService(IUnitOfWork unitOfWork) : IActorService
    {
        readonly IUnitOfWork _unitOfWork = unitOfWork;

        /// <inheritdoc />
        public async Task<ActorDto> CreateActorAsync(ActorCreateDto dto)
        {
            var actor = new Actor { Name = dto.Name, BirthYear = dto.BirthYear };

            _unitOfWork.Actors.Add(actor);
            await _unitOfWork.CompleteAsync();
            return DtoMapper.ActorToDto(actor);
        }

        /// <inheritdoc />
        public async Task<bool> DeleteActorAsync(int id)
        {
            Actor? actor = await _unitOfWork.Actors.GetActorAsync(id, true);

            if (actor == null)
            {
                return false;
            }
            _unitOfWork.Actors.Remove(actor);
            await _unitOfWork.CompleteAsync();
            return true;
        }

        /// <inheritdoc />
        public async Task<ActorDetailedDto?> GetActorAsync(int id, bool includeMovies)
        {
            Actor? actor = await _unitOfWork.Actors.GetActorAsync(id, false, includeMovies);

            if (actor == null)
            {
                return null;
            }

            return DtoMapper.ActorToDetailedDto(actor, includeMovies);
        }

        /// <inheritdoc />
        public async Task<IEnumerable<ActorDetailedDto>> GetActorsAsync(bool includeMovies)
        {
            IEnumerable<Actor> actors = await _unitOfWork.Actors.GetAllAsync(includeMovies);

            return actors
                .Select(actor => DtoMapper.ActorToDetailedDto(actor, includeMovies))
                .ToList();
        }

        /// <inheritdoc />
        public async Task<PagedResult<ActorDetailedDto>> GetActorsPagedAsync(
            bool includeMovies,
            PagingParameters paging
        )
        {
            PagedResult<Actor> actors = await _unitOfWork.Actors.GetAllPagedAsync(
                includeMovies,
                paging
            );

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

        /// <inheritdoc />
        public async Task<bool> UpdateActorAsync(int id, ActorUpdateDto dto)
        {
            Actor? actor = await _unitOfWork.Actors.GetActorAsync(id, true);

            if (actor == null)
            {
                return false;
            }

            actor.Name = dto.Name;
            actor.BirthYear = dto.BirthYear;

            await _unitOfWork.CompleteAsync();
            return true;
        }
    }
}
