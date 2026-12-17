using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace MovieCore.DTOs.Update
{
    /// <summary>Provides the values used to replace a movie's editable data.</summary>
    public class UpdateMovieDto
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

        /// <summary>Gets or sets movie details, or null to remove them.</summary>
        public UpdateMovieDetailsDto? Details { get; set; }
    }
}
