using MovieCore.DomainContracts;
using MovieCore.DTOs.Create;
using MovieCore.DTOs.Query;
using MovieCore.DTOs.Read;
using MovieServiceContracts.Genres;
using MovieServices.Mapping;

namespace MovieServices.Genres
{
    /// <summary>
    /// Implements genre operations using the unit of work.
    /// </summary>
    /// <param name="unitOfWork">The unit of work used to access genres.</param>
    public class GenreService(IUnitOfWork unitOfWork) : IGenreService
    {
        private readonly IUnitOfWork _unitOfWork = unitOfWork;

        /// <inheritdoc />
        public Task<GenreDto> CreateGenreAsync(GenreCreateDto dto)
        {
            throw new NotImplementedException();
        }

        /// <inheritdoc />
        public Task<bool> DeleteGenreAsync(int id)
        {
            throw new NotImplementedException();
        }

        /// <inheritdoc />
        public async Task<GenreDto?> GetGenreAsync(int id)
        {
            var genre = await _unitOfWork.Genres.GetSingleGenreAsync(id, false);
            return genre is null ? null : DtoMapper.GenreToDto(genre);
        }

        /// <inheritdoc />
        public async Task<IEnumerable<GenreDto>> GetGenresAsync()
        {
            var genres = await _unitOfWork.Genres.GetAllGenresAsync();
            return genres.Select(DtoMapper.GenreToDto).ToList();
        }

        /// <inheritdoc />
        public async Task<PagedResult<GenreDto>> GetGenresPagedAsync(PagingParameters paging)
        {
            var genres = await _unitOfWork.Genres.GetAllGenresPagedAsync(paging);
            return new PagedResult<GenreDto>
            {
                TotalItems = genres.TotalItems,
                CurrentPage = genres.CurrentPage,
                PageSize = genres.PageSize,
                TotalPages = genres.TotalPages,
                Items = genres.Items.Select(DtoMapper.GenreToDto).ToList(),
            };
        }

        /// <inheritdoc />
        public Task<bool> UpdateGenreAsync(int id, GenreCreateDto dto)
        {
            throw new NotImplementedException();
        }
    }
}
