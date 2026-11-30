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

        public static MovieDetailedDto MovieToDetailedDto(Movie movie)
        {
            return new MovieDetailedDto
            {
                Id = movie.Id,
                Year = movie.Year,
                Duration = movie.Duration,
                Title = movie.Title,
                Genres = movie.Genres.Select(GenreToDto).ToList(),

                Details = movie.Details is null
                    ? null
                    : new DetailsDto
                    {
                        Budget = movie.Details.Budget,
                        Synopsis = movie.Details.Synopsis,
                        Language = movie.Details.Language,
                    },

                Reviews = movie.Reviews.Select(ReviewToDto).ToList(),

                Roles = movie.Roles.Select(RoleToDto).ToList(),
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

        public static ActorDetailedDto ActorToDetailedDto(Actor actor)
        {
            return new ActorDetailedDto
            {
                Id = actor.Id,
                Name = actor.Name,
                BirthYear = actor.BirthYear,
                Movies = actor
                    .Roles.Select(role => role.Movie)
                    .DistinctBy(movie => movie.Id)
                    .Select(MovieToDto)
                    .ToList(),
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

        public static RoleDto RoleToDto(Role role)
        {
            return new RoleDto
            {
                Id = role.Id,
                MovieId = role.MovieId,
                ActorId = role.ActorId,
                ActorName = role.Actor.Name,
                CharacterName = role.CharacterName,
            };
        }

        public static GenreDto GenreToDto(Genre genre)
        {
            return new GenreDto { Id = genre.Id, GenreName = genre.GenreName };
        }
    }
}
