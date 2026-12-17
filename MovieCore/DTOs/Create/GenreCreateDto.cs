using System.ComponentModel.DataAnnotations;

namespace MovieCore.DTOs.Create
{
    /// <summary>Provides the name of a genre to create or update.</summary>
    public class GenreCreateDto
    {
        /// <summary>Gets or sets the genre name.</summary>
        [Required]
        [StringLength(50)]
        public string GenreName { get; set; } = string.Empty;
    }
}
