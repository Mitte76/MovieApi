using System.ComponentModel.DataAnnotations;

namespace MovieCore.Models
{
    /// <summary>Represents a genre that can be assigned to movies.</summary>
    public class Genre
    {
        /// <summary>Gets or sets the genre ID.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the genre name.</summary>
        [Required]
        [StringLength(50)]
        public string GenreName { get; set; } = string.Empty;

        /// <summary>Gets or sets the movies assigned to this genre.</summary>
        public ICollection<Movie> Movies { get; set; } = [];
    }
}
