using System.ComponentModel.DataAnnotations;

namespace MovieCore.DTOs.Create
{
    /// <summary>Provides the values required to create a review.</summary>
    public class ReviewCreateDto
    {
        /// <summary>Gets or sets the ID of the movie being reviewed.</summary>
        [Range(1, int.MaxValue)]
        public int MovieId { get; set; }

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
    }
}
