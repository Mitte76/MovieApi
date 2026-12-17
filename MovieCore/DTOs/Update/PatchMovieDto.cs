using System.ComponentModel.DataAnnotations;

namespace MovieCore.DTOs.Update
{
    /// <summary>Defines the movie fields that can be changed through JSON Patch.</summary>
    public class PatchMovieDto
    {
        /// <summary>Gets or sets the movie title.</summary>
        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the movie's release date.</summary>
        public DateOnly ReleaseDate { get; set; }

        /// <summary>Gets or sets the movie duration.</summary>
        [Required]
        [StringLength(20)]
        public string Duration { get; set; } = string.Empty;

        /// <summary>Gets or sets movie details.</summary>
        public UpdateMovieDetailsDto? Details { get; set; }
    }
}
