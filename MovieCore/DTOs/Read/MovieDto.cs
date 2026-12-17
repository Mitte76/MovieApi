using System.ComponentModel.DataAnnotations;

namespace MovieCore.DTOs.Read
{
    /// <summary>Represents a movie response with its basic genre data.</summary>
    public class MovieDto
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

        /// <summary>Gets or sets the movie's genres.</summary>
        public ICollection<GenreDto> Genres { get; set; } = [];
    }
}
