using System.ComponentModel.DataAnnotations;

namespace MovieCore.Models
{
    /// <summary>Represents a review for a movie.</summary>
    public class Review
    {
        /// <summary>Gets or sets the review ID.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the rating, from 1 to 5.</summary>
        [Range(1, 5)]
        public int Rating { get; set; }

        /// <summary>Gets or sets the reviewer's name.</summary>
        [Required]
        [StringLength(100)]
        public string ReviewerName { get; set; } = string.Empty;

        /// <summary>Gets or sets the review text.</summary>
        [Required]
        [StringLength(2000)]
        public string Comment { get; set; } = string.Empty;

        /// <summary>Gets or sets the movie being reviewed.</summary>
        public Movie Movie { get; set; } = null!;

        /// <summary>Gets or sets the ID of the movie being reviewed.</summary>
        public int MovieId { get; set; }
    }
}
