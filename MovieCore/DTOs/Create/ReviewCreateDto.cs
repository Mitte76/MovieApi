using System.ComponentModel.DataAnnotations;

namespace MovieCore.DTOs.Create
{
    public class ReviewCreateDto
    {
        [Range(1, int.MaxValue)]
        public int MovieId { get; set; }

        [Range(1, 5)]
        public int Rating { get; set; }

        [Required]
        [StringLength(100)]
        public string ReviewerName { get; set; } = string.Empty;

        [Required]
        [StringLength(2000)]
        public string Comment { get; set; } = string.Empty;
    }
}
