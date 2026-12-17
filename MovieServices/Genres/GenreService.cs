using MovieCore.DomainContracts;
using MovieCore.DTOs.Create;
using MovieCore.DTOs.Query;
using MovieCore.DTOs.Read;
using MovieCore.Models;
using MovieServiceContracts.Genres;
using MovieServiceContracts.Results;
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
        public async Task<ServiceResult<GenreDto>> CreateGenreAsync(GenreCreateDto dto)
        {
            var genreName = dto.GenreName.Trim();
            if (string.IsNullOrWhiteSpace(genreName))
            {
                return ServiceResult<GenreDto>.Failure(
                    new ServiceError(ServiceErrorType.Validation, "Genre name must not be empty")
                );
            }

            if (await _unitOfWork.Genres.AnyWithNameAsync(genreName))
            {
                return ServiceResult<GenreDto>.Failure(
                    new ServiceError(ServiceErrorType.Validation, "Genre already exists")
                );
            }

            Genre genre = new Genre() { GenreName = genreName };

            _unitOfWork.Genres.Add(genre);
            await _unitOfWork.CompleteAsync();

            return ServiceResult<GenreDto>.Success(DtoMapper.GenreToDto(genre));
        }

        /// <inheritdoc />
        public async Task<ServiceResult<bool>> DeleteGenreAsync(int id)
        {
            var genre = await _unitOfWork.Genres.GetSingleGenreAsync(id, true);

            if (genre == null)
            {
                return ServiceResult<bool>.Failure(
                    new ServiceError(ServiceErrorType.NotFound, "Genre not found.")
                );
            }
            _unitOfWork.Genres.Remove(genre);
            await _unitOfWork.CompleteAsync();

            return ServiceResult<bool>.Success(true);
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
        public async Task<ServiceResult<bool>> UpdateGenreAsync(int id, GenreCreateDto dto)
        {
            await using var transaction = await _unitOfWork.BeginDocumentaryTransactionAsync();
            var genre = await _unitOfWork.Genres.GetSingleGenreAsync(id, true);

            if (genre == null)
            {
                return ServiceResult<bool>.Failure(
                    new ServiceError(ServiceErrorType.NotFound, "Genre not found.")
                );
            }

            var genreName = dto.GenreName.Trim();
            if (string.IsNullOrWhiteSpace(genreName))
            {
                return ServiceResult<bool>.Failure(
                    new ServiceError(ServiceErrorType.Validation, "Genre name must not be empty")
                );
            }

            if (await _unitOfWork.Genres.AnyWithNameAsync(genreName, id))
            {
                return ServiceResult<bool>.Failure(
                    new ServiceError(ServiceErrorType.Validation, "Genre already exists")
                );
            }

            if (DocumentaryRules.IsDocumentary(genreName)
                && await _unitOfWork.Genres.HasMoviesExceedingDocumentaryLimitsAsync(id))
            {
                return ServiceResult<bool>.Failure(new ServiceError(
                    ServiceErrorType.Validation,
                    "The genre cannot be named Documentary while linked movies exceed documentary limits."
                ));
            }

            genre.GenreName = genreName;
            await _unitOfWork.CompleteAsync();
            await transaction.CommitAsync();

            return ServiceResult<bool>.Success(true);
        }
    }
}
