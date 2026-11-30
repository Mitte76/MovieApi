using MovieApi.DTOs.Read;
using MovieApi.Models;

namespace MovieApi.Mapping
{
    public static class DtoMapper
    {
        public static MovieDto MovieToDto(Movie movie)
        {
            return new MovieDto
            {
                Id = movie.Id,
                Year = movie.Year,
                Duration = movie.Duration,
                Title = movie.Title,
                Genres = movie.Genres.Select(GenreToDto).ToList(),
            };
        }

        public static MovieDetailedDto MovieToDetailedDto(
            Movie movie,
            bool includeActors = true,
            bool includeDetails = true,
            bool includeGenres = true,
            bool includeReviews = true
        )
        {
            //        Movies = includeMovies
            //? actor
            //    .MovieActors.Select(movieActor => movieActor.Movie)
            //    .DistinctBy(movie => movie.Id)
            //    .Select(MovieToDto)
            //    .ToList()
            //: null,

            return new MovieDetailedDto
            {
                Id = movie.Id,
                Year = movie.Year,
                Duration = movie.Duration,
                Title = movie.Title,
                //Genres = movie.Genres.Select(GenreToDto).ToList(),
                Genres = includeGenres ? movie.Genres.Select(GenreToDto).ToList() : null,

                Details = includeDetails ? MovieDetailsToDto(movie.Details) : null,
                Reviews = includeReviews ? movie.Reviews.Select(ReviewToDto).ToList() : null,
                Actors = includeActors
                    ? movie.MovieActors.Select(movieActor => ActorToDto(movieActor.Actor)).ToList()
                    : null,
                MovieActors = movie.MovieActors.Select(MovieActorToDto).ToList(),
            };
        }

        public static DetailsDto? MovieDetailsToDto(MovieDetails? details)
        {
            if (details is null)
            {
                return null;
            }

            return new DetailsDto
            {
                Budget = details.Budget,
                Synopsis = details.Synopsis,
                Language = details.Language,
            };
        }

        public static ActorDto ActorToDto(Actor actor)
        {
            return new ActorDto
            {
                Id = actor.Id,
                Name = actor.Name,
                BirthYear = actor.BirthYear,
            };
        }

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

        public static MovieActorDto MovieActorToDto(MovieActor movieActor)
        {
            return new MovieActorDto
            {
                MovieId = movieActor.MovieId,
                ActorId = movieActor.ActorId,
                ActorName = movieActor.Actor.Name,
                Role = movieActor.Role,
            };
        }

        public static GenreDto GenreToDto(Genre genre)
        {
            return new GenreDto { Id = genre.Id, GenreName = genre.GenreName };
        }
    }
}
