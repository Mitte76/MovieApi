using MovieCore.DomainContracts;
using MovieCore.DTOs.Create;
using MovieCore.DTOs.Query;
using MovieCore.DTOs.Read;
using MovieCore.DTOs.Update;
using MovieCore.Models;
using MovieServiceContracts.Movies;
using MovieServices.Mapping;

namespace MovieServices.Movies
{
    public class MovieService(IUnitOfWork unitOfWork) : IMovieService
    {
        readonly IUnitOfWork _unitOfWork = unitOfWork;

        public async Task<MovieDto> CreateMovieAsync(MovieCreateDto dtoMovie)
        {
            var genreIds = dtoMovie.GenreIds.Distinct().ToArray();
            var genres = (await _unitOfWork.Genres.GetGenresForMovieAsync(genreIds)).ToList();

            var actorIds = dtoMovie.ActorIds.Distinct().ToArray();
            var actors = (await _unitOfWork.Actors.GetActorsForMovieAsync(actorIds)).ToList();

            var movie = new Movie
            {
                Year = dtoMovie.Year,
                Duration = dtoMovie.Duration,
                Title = dtoMovie.Title,
                Genres = genres,
                MovieActors = actors
                    .Select(actor => new MovieActor { ActorId = actor.Id })
                    .ToList(),
                Reviews = dtoMovie
                    .Reviews.Select(review => new Review
                    {
                        Rating = review.Rating,
                        ReviewerName = review.ReviewerName,
                        Comment = review.Comment,
                    })
                    .ToList(),
                Details = dtoMovie.Details is null
                    ? null
                    : new MovieDetails
                    {
                        Budget = dtoMovie.Details.Budget,
                        Synopsis = dtoMovie.Details.Synopsis,
                        Language = dtoMovie.Details.Language,
                    },
            };

            _unitOfWork.Movies.Add(movie);
            await _unitOfWork.CompleteAsync();

            return DtoMapper.MovieToDto(movie);
        }

        public async Task<bool> DeleteMovieAsync(int id)
        {
            Movie? movie = await _unitOfWork.Movies.GetSingleAsync(
                id,
                new MovieIncludeOptions(),
                true
            );

            if (movie == null)
            {
                return false;
            }

            _unitOfWork.Movies.Remove(movie);

            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<MovieDetailedDto?> GetMovieAsync(int id, MovieIncludeOptions include)
        {
            var includeDetails = include.ShowDetails || include.ShowAll;
            var includeReviews = include.ShowReviews || include.ShowAll;
            var includeRoles = include.ShowRoles || include.ShowAll;
            var includeActors = include.ShowActors || include.ShowAll;
            var includeGenre = include.ShowGenre || include.ShowAll;

            var movie = await _unitOfWork.Movies.GetSingleAsync(id, include, false);
            if (movie == null)
            {
                return null;
            }

            MovieDetailedDto movieDetailedDto = DtoMapper.MovieToDetailedDto(
                movie,
                includeRoles,
                includeActors,
                includeDetails,
                includeGenre,
                includeReviews
            );

            return movieDetailedDto;
        }

        public async Task<MovieDetailedDto?> GetMovieDetailsAsync(int id)
        {
            var movie = await _unitOfWork.Movies.GetSingleAsync(
                id,
                new MovieIncludeOptions() { ShowAll = true },
                false
            );

            if (movie == null)
            {
                return null;
            }
            MovieDetailedDto movieDetailedDto = DtoMapper.MovieToDetailedDto(movie);

            return movieDetailedDto;
        }

        public async Task<IEnumerable<MovieDetailedDto>> GetMoviesAsync(
            MovieFilter filter,
            MovieIncludeOptions include
        )
        {
            var includeDetails = include.ShowDetails || include.ShowAll;
            var includeReviews = include.ShowReviews || include.ShowAll;
            var includeActors = include.ShowActors || include.ShowAll;
            var includeRoles = include.ShowRoles || include.ShowAll;
            var includeGenre = include.ShowGenre || include.ShowAll;

            var movies = await _unitOfWork.Movies.GetAllFilteredAsync(filter, include);

            return movies
                .Select(movie =>
                    DtoMapper.MovieToDetailedDto(
                        movie,
                        includeRoles,
                        includeActors,
                        includeDetails,
                        includeGenre,
                        includeReviews
                    )
                )
                .ToList();
        }

        public async Task<PagedResult<MovieDetailedDto>> GetMoviesPagedAsync(
            MovieFilter filter,
            MovieIncludeOptions include,
            PagingParameters paging
        )
        {
            var includeDetails = include.ShowDetails || include.ShowAll;
            var includeReviews = include.ShowReviews || include.ShowAll;
            var includeActors = include.ShowActors || include.ShowAll;
            var includeRoles = include.ShowRoles || include.ShowAll;
            var includeGenre = include.ShowGenre || include.ShowAll;

            var movies = await _unitOfWork.Movies.GetAllFilteredPagedAsync(filter, include, paging);

            return new PagedResult<MovieDetailedDto>
            {
                TotalItems = movies.TotalItems,
                CurrentPage = movies.CurrentPage,
                PageSize = movies.PageSize,
                TotalPages = movies.TotalPages,
                Items = movies
                    .Items.Select(movie =>
                        DtoMapper.MovieToDetailedDto(
                            movie,
                            includeRoles,
                            includeActors,
                            includeDetails,
                            includeGenre,
                            includeReviews
                        )
                    )
                    .ToList(),
            };
        }

        public Task<bool> UpdateMovieAsync(int id, UpdateMovieDto dto)
        {
            throw new NotImplementedException();
        }
    }
}
