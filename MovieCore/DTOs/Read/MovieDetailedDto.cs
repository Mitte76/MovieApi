using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace MovieCore.DTOs.Read
{
    /// <summary>Represents a movie response with optionally included related data.</summary>
    public class MovieDetailedDto
    {
        /// <summary>Gets or sets the movie ID.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the movie's release date.</summary>
        public DateOnly ReleaseDate { get; set; }

        /// <summary>Gets or sets the movie duration.</summary>
        public string Duration { get; set; } = string.Empty;

        /// <summary>Gets or sets the movie title.</summary>
        [Required]
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets included genres; omitted when not requested.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public ICollection<GenreDto>? Genres { get; set; }

        /// <summary>Gets or sets included details; omitted when not requested.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public DetailsDto? Details { get; set; }

        /// <summary>Gets or sets included reviews; omitted when not requested.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public ICollection<ReviewDto>? Reviews { get; set; }

        /// <summary>Gets or sets included actors; omitted when not requested.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public ICollection<ActorDto>? Actors { get; set; }

        /// <summary>Gets or sets included actor-role associations; omitted when not requested.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public ICollection<MovieActorDto>? MovieActors { get; set; }
    }
}
