using MovieCore.DTOs.Read;
using MovieCore.Models;

namespace MovieServices.Mapping
{
    /// <summary>
    /// Maps domain entities to API data transfer objects.
    /// </summary>
    public static class DtoMapper
    {
        /// <summary>
        /// Maps a movie entity to its basic DTO.
        /// </summary>
        /// <param name="movie">The movie entity to map.</param>
        /// <returns>The movie DTO.</returns>
        public static MovieDto MovieToDto(Movie movie)
        {
            return new MovieDto
            {
                Id = movie.Id,
                ReleaseDate = movie.ReleaseDate,
                Duration = movie.Duration,
                Title = movie.Title,
                Genres = movie.Genres.Select(GenreToDto).ToList(),
            };
        }

        /// <summary>
        /// Maps a movie entity to a detailed DTO, including the requested related data.
        /// </summary>
        /// <param name="movie">The movie entity to map.</param>
        /// <param name="includeRoles">Whether to include actor roles.</param>
        /// <param name="includeActors">Whether to include actors.</param>
        /// <param name="includeDetails">Whether to include movie details.</param>
        /// <param name="includeGenres">Whether to include genres.</param>
        /// <param name="includeReviews">Whether to include reviews.</param>
        /// <returns>The detailed movie DTO.</returns>
        public static MovieDetailedDto MovieToDetailedDto(
            Movie movie,
            bool includeRoles = true,
            bool includeActors = true,
            bool includeDetails = true,
            bool includeGenres = true,
            bool includeReviews = true
        )
        {
            return new MovieDetailedDto
            {
                Id = movie.Id,
                ReleaseDate = movie.ReleaseDate,
                Duration = movie.Duration,
                Title = movie.Title,
                Genres = includeGenres ? movie.Genres.Select(GenreToDto).ToList() : null,

                Details = includeDetails ? MovieDetailsToDto(movie.Details) : null,
                Reviews = includeReviews ? movie.Reviews.Select(ReviewToDto).ToList() : null,
                Actors = includeActors
                    ? movie.MovieActors.Select(movieActor => ActorToDto(movieActor.Actor)).ToList()
                    : null,
                MovieActors = includeRoles
                    ? movie.MovieActors.Select(MovieActorToDto).ToList()
                    : null,
            };
        }

        /// <summary>
        /// Maps movie details to a DTO.
        /// </summary>
        /// <param name="details">The movie details to map, if present.</param>
        /// <returns>The details DTO, or null if no details exist.</returns>
        public static DetailsDto? MovieDetailsToDto(MovieDetails? details)
        {
            if (details is null)
            {
                return null;
            }

            return new DetailsDto
            {
                BudgetMin = details.BudgetMin,
                BudgetMax = details.BudgetMax,
                Synopsis = details.Synopsis,
                Language = details.Language,
            };
        }

        /// <summary>
        /// Maps an actor entity to its basic DTO.
        /// </summary>
        /// <param name="actor">The actor entity to map.</param>
        /// <returns>The actor DTO.</returns>
        public static ActorDto ActorToDto(Actor actor)
        {
            return new ActorDto
            {
                Id = actor.Id,
                Name = actor.Name,
                BirthYear = actor.BirthYear,
            };
        }

        /// <summary>
        /// Maps an actor entity to a detailed DTO.
        /// </summary>
        /// <param name="actor">The actor entity to map.</param>
        /// <param name="includeMovies">Whether to include the actor's movies.</param>
        /// <returns>The detailed actor DTO.</returns>
        public static ActorDetailedDto ActorToDetailedDto(Actor actor, bool includeMovies)
        {
            return new ActorDetailedDto
            {
                Id = actor.Id,
                Name = actor.Name,
                BirthYear = actor.BirthYear,
                Movies = includeMovies
                    ? actor
                        .MovieActors.Select(movieActor => movieActor.Movie)
                        .DistinctBy(movie => movie.Id)
                        .Select(MovieToDto)
                        .ToList()
                    : null,
            };
        }

        /// <summary>
        /// Maps a review entity to its DTO.
        /// </summary>
        /// <param name="review">The review entity to map.</param>
        /// <returns>The review DTO.</returns>
        public static ReviewDto ReviewToDto(Review review)
        {
            return new ReviewDto
            {
                Id = review.Id,
                Rating = review.Rating,
                ReviewerName = review.ReviewerName,
                Comment = review.Comment,
            };
        }

        /// <summary>
        /// Maps a movie-actor association to its DTO.
        /// </summary>
        /// <param name="movieActor">The movie-actor association to map.</param>
        /// <returns>The movie-actor DTO.</returns>
        public static MovieActorDto MovieActorToDto(MovieActor movieActor)
        {
            return new MovieActorDto { ActorName = movieActor.Actor.Name, Role = movieActor.Role };
        }

        /// <summary>
        /// Maps a genre entity to its DTO.
        /// </summary>
        /// <param name="genre">The genre entity to map.</param>
        /// <returns>The genre DTO.</returns>
        public static GenreDto GenreToDto(Genre genre)
        {
            return new GenreDto { Id = genre.Id, GenreName = genre.GenreName };
        }
    }
}
