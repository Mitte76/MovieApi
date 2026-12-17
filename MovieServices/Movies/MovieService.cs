using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.JsonPatch.SystemTextJson;
using MovieCore.DomainContracts;
using MovieCore.DTOs.Create;
using MovieCore.DTOs.Query;
using MovieCore.DTOs.Read;
using MovieCore.DTOs.Update;
using MovieCore.Models;
using MovieServiceContracts.Movies;
using MovieServiceContracts.Results;
using MovieServices.Mapping;
using MovieServices.Reviews;

namespace MovieServices.Movies
{
    public class MovieService(IUnitOfWork unitOfWork) : IMovieService
    {
        readonly IUnitOfWork _unitOfWork = unitOfWork;

        public async Task<ServiceResult<MovieDto>> CreateMovieAsync(MovieCreateDto dtoMovie)
        {
            await using var transaction = await _unitOfWork.BeginDocumentaryTransactionAsync();
            var genreIds = dtoMovie.GenreIds.Distinct().ToArray();
            var genres = (await _unitOfWork.Genres.GetGenresForMovieAsync(genreIds)).ToList();

            var actorIds = dtoMovie.ActorIds.Distinct().ToArray();
            var actors = (await _unitOfWork.Actors.GetActorsForMovieAsync(actorIds)).ToList();

            var errors = DocumentaryErrors(genres, actorIds.Length, dtoMovie.Details?.BudgetMax);
            if (await _unitOfWork.Movies.AnyWithTitleAsync(dtoMovie.Title))
            {
                errors.Add(new ServiceError(ServiceErrorType.Validation, "A movie with this title already exists.", nameof(dtoMovie.Title)));
            }
            if (dtoMovie.Details is not null && BudgetRange.Validate(dtoMovie.Details.BudgetMin, dtoMovie.Details.BudgetMax) is string budgetError)
            {
                errors.Add(new ServiceError(ServiceErrorType.Validation, budgetError, nameof(dtoMovie.Details)));
            }
            var reviewLimit = ReviewLimit.ForMovie(dtoMovie.ReleaseDate, ReviewLimit.Today(TimeProvider.System));
            if (dtoMovie.Reviews.Count > reviewLimit)
            {
                errors.Add(new ServiceError(
                    ServiceErrorType.Validation,
                    $"A movie may have at most {reviewLimit} reviews.",
                    nameof(dtoMovie.Reviews)
                ));
            }
            if (genres.Count != genreIds.Length)
            {
                errors.Add(
                    new ServiceError(
                        ServiceErrorType.Validation,
                        "One or more genre IDs do not exist.",
                        nameof(dtoMovie.GenreIds)
                    )
                );
            }

            if (actors.Count != actorIds.Length)
            {
                errors.Add(
                    new ServiceError(
                        ServiceErrorType.Validation,
                        "One or more actor IDs do not exist.",
                        nameof(dtoMovie.ActorIds)
                    )
                );
            }

            if (errors.Count > 0)
            {
                return ServiceResult<MovieDto>.Failure(errors.ToArray());
            }

            var movie = new Movie
            {
                ReleaseDate = dtoMovie.ReleaseDate,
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
                        BudgetMin = dtoMovie.Details.BudgetMin,
                        BudgetMax = dtoMovie.Details.BudgetMax,
                        Synopsis = dtoMovie.Details.Synopsis,
                        Language = dtoMovie.Details.Language,
                    },
            };

            _unitOfWork.Movies.Add(movie);
            await _unitOfWork.CompleteAsync();
            await transaction.CommitAsync();

            return ServiceResult<MovieDto>.Success(DtoMapper.MovieToDto(movie));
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

        public async Task<ServiceResult<bool>> UpdateMovieAsync(int id, UpdateMovieDto dto)
        {
            await using var transaction = await _unitOfWork.BeginDocumentaryTransactionAsync();
            var movie = await _unitOfWork.Movies.GetSingleForUpdateAsync(id);
            if (movie is null)
            {
                return ServiceResult<bool>.Failure(
                    new ServiceError(ServiceErrorType.NotFound, "Movie not found.")
                );
            }

            return await UpdateLoadedMovieAsync(movie, dto, transaction);
        }

        public async Task<ServiceResult<bool>> PatchMovieAsync(int id, JsonPatchDocument<PatchMovieDto> patch)
        {
            if (patch.Operations.Count > 32)
            {
                return ServiceResult<bool>.Failure(new ServiceError(ServiceErrorType.Validation, "A patch may contain at most 32 operations.", "patch"));
            }
            foreach (var operation in patch.Operations)
            {
                if (operation is null || operation.op is not ("add" or "remove" or "replace" or "move" or "copy" or "test")
                    || !IsPatchPath(operation.path)
                    || ((operation.op is "move" or "copy") && !IsPatchPath(operation.from)))
                {
                    return ServiceResult<bool>.Failure(new ServiceError(ServiceErrorType.Validation, "Invalid patch operation or path.", "patch"));
                }
            }

            await using var transaction = await _unitOfWork.BeginDocumentaryTransactionAsync();
            var movie = await _unitOfWork.Movies.GetSingleForUpdateAsync(id);
            if (movie is null)
            {
                return ServiceResult<bool>.Failure(new ServiceError(ServiceErrorType.NotFound, "Movie not found."));
            }

            var candidate = new PatchMovieDto
            {
                Title = movie.Title,
                ReleaseDate = movie.ReleaseDate,
                Duration = movie.Duration,
                Details = movie.Details is null ? null : new UpdateMovieDetailsDto
                {
                    BudgetMin = movie.Details.BudgetMin,
                    BudgetMax = movie.Details.BudgetMax,
                    Synopsis = movie.Details.Synopsis,
                    Language = movie.Details.Language,
                },
            };
            var errors = new List<ServiceError>();
            patch.ApplyTo(candidate, error =>
            {
                var path = error.Operation.path ?? string.Empty;
                var missingDetails = candidate.Details is null && path.StartsWith("/details/", StringComparison.OrdinalIgnoreCase);
                errors.Add(new ServiceError(ServiceErrorType.Validation,
                    missingDetails ? "The movie has no details. Provide a complete details object to create them." : error.ErrorMessage,
                    missingDetails ? "details" : "patch"));
            });
            if (errors.Count > 0)
            {
                return ServiceResult<bool>.Failure(errors.ToArray());
            }

            ValidatePatchObject(candidate, string.Empty, errors);
            if (candidate.Details is not null)
            {
                ValidatePatchObject(candidate.Details, "Details.", errors);
            }
            if (errors.Count > 0)
            {
                return ServiceResult<bool>.Failure(errors.ToArray());
            }

            var update = new UpdateMovieDto
            {
                Title = candidate.Title,
                ReleaseDate = candidate.ReleaseDate,
                Duration = candidate.Duration,
                Details = candidate.Details,
                GenreIds = movie.Genres.Select(genre => genre.Id).ToArray(),
                ActorIds = movie.MovieActors.Select(actor => actor.ActorId).ToArray(),
            };
            return await UpdateLoadedMovieAsync(movie, update, transaction);
        }

        private static bool IsPatchPath(string? path) => path is not null && new[]
        {
            "/title", "/releaseDate", "/duration", "/details", "/details/budgetMin",
            "/details/budgetMax", "/details/synopsis", "/details/language",
        }.Contains(path, StringComparer.OrdinalIgnoreCase);

        private static void ValidatePatchObject(object value, string prefix, List<ServiceError> errors)
        {
            var results = new List<ValidationResult>();
            Validator.TryValidateObject(value, new ValidationContext(value), results, validateAllProperties: true);
            foreach (var result in results)
            {
                foreach (var member in result.MemberNames.DefaultIfEmpty(string.Empty))
                {
                    errors.Add(new ServiceError(ServiceErrorType.Validation, result.ErrorMessage ?? "Invalid value.", prefix + member));
                }
            }
        }

        private async Task<ServiceResult<bool>> UpdateLoadedMovieAsync(Movie movie, UpdateMovieDto dto, IDocumentaryTransaction transaction)
        {
            var id = movie.Id;
            var genreIds = dto.GenreIds.Distinct().ToArray();
            var genres = (await _unitOfWork.Genres.GetGenresForMovieAsync(genreIds)).ToList();
            var actorIds = dto.ActorIds.Distinct().ToArray();
            var actors = (await _unitOfWork.Actors.GetActorsForMovieAsync(actorIds)).ToList();

            var errors = DocumentaryErrors(genres, actorIds.Length, dto.Details?.BudgetMax);
            if (await _unitOfWork.Movies.AnyWithTitleAsync(dto.Title, id))
            {
                errors.Add(new ServiceError(ServiceErrorType.Validation, "A movie with this title already exists.", nameof(dto.Title)));
            }
            if (dto.Details is not null && BudgetRange.Validate(dto.Details.BudgetMin, dto.Details.BudgetMax) is string budgetError)
            {
                errors.Add(new ServiceError(ServiceErrorType.Validation, budgetError, nameof(dto.Details)));
            }
            if (genres.Count != genreIds.Length)
            {
                errors.Add(
                    new ServiceError(
                        ServiceErrorType.Validation,
                        "One or more genre IDs do not exist.",
                        nameof(dto.GenreIds)
                    )
                );
            }

            if (actors.Count != actorIds.Length)
            {
                errors.Add(
                    new ServiceError(
                        ServiceErrorType.Validation,
                        "One or more actor IDs do not exist.",
                        nameof(dto.ActorIds)
                    )
                );
            }

            if (errors.Count > 0)
            {
                return ServiceResult<bool>.Failure(errors.ToArray());
            }

            movie.Title = dto.Title;
            movie.ReleaseDate = dto.ReleaseDate;
            movie.Duration = dto.Duration;
            movie.Genres = genres;

            var movieActorsToRemove = movie
                .MovieActors.Where(movieActor => !actorIds.Contains(movieActor.ActorId))
                .ToList();
            _unitOfWork.Movies.RemoveMovieActors(movieActorsToRemove);

            foreach (var actor in actors)
            {
                if (!movie.MovieActors.Any(movieActor => movieActor.ActorId == actor.Id))
                {
                    movie.MovieActors.Add(new MovieActor { ActorId = actor.Id });
                }
            }

            if (dto.Details is null)
            {
                if (movie.Details is not null)
                {
                    _unitOfWork.Movies.RemoveDetails(movie.Details);
                    movie.Details = null;
                }
            }
            else if (movie.Details is null)
            {
                movie.Details = new MovieDetails
                {
                    BudgetMin = dto.Details.BudgetMin,
                    BudgetMax = dto.Details.BudgetMax,
                    Synopsis = dto.Details.Synopsis,
                    Language = dto.Details.Language,
                };
            }
            else
            {
                movie.Details.BudgetMin = dto.Details.BudgetMin;
                movie.Details.BudgetMax = dto.Details.BudgetMax;
                movie.Details.Synopsis = dto.Details.Synopsis;
                movie.Details.Language = dto.Details.Language;
            }

            await _unitOfWork.CompleteAsync();
            await transaction.CommitAsync();
            return ServiceResult<bool>.Success(true);
        }

        public async Task<ServiceResult<MovieActorDto>> AddActorToMovieAsync(
            int movieId,
            int actorId,
            string? role
        )
        {
            await using var transaction = await _unitOfWork.BeginDocumentaryTransactionAsync();
            var movie = await _unitOfWork.Movies.GetSingleForUpdateAsync(movieId);
            if (movie is null)
            {
                return ServiceResult<MovieActorDto>.Failure(
                    new ServiceError(ServiceErrorType.NotFound, $"Movie {movieId} was not found.")
                );
            }

            var actor = await _unitOfWork.Actors.GetActorAsync(actorId, true);
            if (actor is null)
            {
                return ServiceResult<MovieActorDto>.Failure(
                    new ServiceError(ServiceErrorType.NotFound, $"Actor {actorId} was not found.")
                );
            }

            if (movie.MovieActors.Any(movieActor => movieActor.ActorId == actorId))
            {
                return ServiceResult<MovieActorDto>.Failure(
                    new ServiceError(
                        ServiceErrorType.Conflict,
                        "This actor is already linked to the movie."
                    )
                );
            }

            if (DocumentaryRules.IsDocumentary(movie.Genres)
                && movie.MovieActors.Count >= DocumentaryRules.MaximumActors)
            {
                return ServiceResult<MovieActorDto>.Failure(new ServiceError(
                    ServiceErrorType.Validation,
                    "A documentary may have at most 10 actors.",
                    "ActorId"
                ));
            }

            var movieActor = new MovieActor
            {
                MovieId = movieId,
                ActorId = actor.Id,
                Role = role,
                Actor = actor,
            };

            movie.MovieActors.Add(movieActor);
            await _unitOfWork.CompleteAsync();
            await transaction.CommitAsync();
            return ServiceResult<MovieActorDto>.Success(DtoMapper.MovieActorToDto(movieActor));
        }

        private static List<ServiceError> DocumentaryErrors(IEnumerable<Genre> genres, int actorCount, long? budgetMax)
        {
            var errors = new List<ServiceError>();
            if (DocumentaryRules.IsDocumentary(genres))
            {
                if (actorCount > DocumentaryRules.MaximumActors)
                {
                    errors.Add(new ServiceError(ServiceErrorType.Validation, "A documentary may have at most 10 actors.", "ActorIds"));
                }
                if (budgetMax > DocumentaryRules.MaximumBudget)
                {
                    errors.Add(new ServiceError(ServiceErrorType.Validation, "A documentary budget cannot exceed 1000000 USD.", "Details.BudgetMax"));
                }
            }
            return errors;
        }

        public async Task<ServiceResult<bool>> UpdateMovieActorRoleAsync(
            int movieId,
            int actorId,
            string role
        )
        {
            var movie = await _unitOfWork.Movies.GetSingleForUpdateAsync(movieId);
            if (movie is null)
            {
                return ServiceResult<bool>.Failure(
                    new ServiceError(ServiceErrorType.NotFound, "Movie not found.")
                );
            }

            var movieActor = movie.MovieActors.FirstOrDefault(movieActor =>
                movieActor.ActorId == actorId
            );
            if (movieActor is null)
            {
                return ServiceResult<bool>.Failure(
                    new ServiceError(
                        ServiceErrorType.NotFound,
                        "Movie-actor association not found."
                    )
                );
            }

            movieActor.Role = role;
            await _unitOfWork.CompleteAsync();
            return ServiceResult<bool>.Success(true);
        }
    }
}
