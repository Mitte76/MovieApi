using System.ComponentModel.DataAnnotations;

namespace MovieCore.DTOs.Read
{
    /// <summary>Represents a review response.</summary>
    public class ReviewDto
    {
        /// <summary>Gets or sets the review ID.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the rating, from 1 to 5.</summary>
        [Range(1, 5)]
        public int Rating { get; set; }

        /// <summary>Gets or sets the reviewer's name.</summary>
        [Required]
        public string ReviewerName { get; set; } = string.Empty;

        /// <summary>Gets or sets the review text.</summary>
        [Required]
        public string Comment { get; set; } = string.Empty;
    }
}
