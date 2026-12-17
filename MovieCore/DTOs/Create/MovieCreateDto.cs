using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using MovieCore.DTOs.Read;

namespace MovieCore.DTOs.Create
{
    /// <summary>Provides the values required to create a movie and its related data.</summary>
    public class MovieCreateDto
    {
        /// <summary>Gets or sets the movie title.</summary>
        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the movie's release date.</summary>
        [JsonRequired]
        public DateOnly ReleaseDate { get; set; }

        /// <summary>Gets or sets the movie duration.</summary>
        [Required]
        [StringLength(20)]
        public string Duration { get; set; } = string.Empty;

        /// <summary>Gets or sets the IDs of genres to associate with the movie.</summary>
        public ICollection<int> GenreIds { get; set; } = [];

        /// <summary>Gets or sets the IDs of actors to associate with the movie.</summary>
        public ICollection<int> ActorIds { get; set; } = [];

        /// <summary>Gets or sets reviews to create with the movie.</summary>
        public ICollection<ReviewCreateDto> Reviews { get; set; } = [];

        /// <summary>Gets or sets optional movie details.</summary>
        public DetailsDto? Details { get; set; }
    }
}
