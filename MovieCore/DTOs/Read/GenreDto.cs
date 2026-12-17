using System.ComponentModel.DataAnnotations;

namespace MovieCore.DTOs.Read
{
    /// <summary>Represents a genre response.</summary>
    public class GenreDto
    {
        /// <summary>Gets or sets the genre ID.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the genre name.</summary>
        [Required]
        public string GenreName { get; set; } = string.Empty;
    }
}
