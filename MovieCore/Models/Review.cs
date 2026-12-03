using System.ComponentModel.DataAnnotations;

namespace MovieCore.Models
{
    public class Review
    {
        public int Id { get; set; }

        [Range(1, 5)]
        public int Rating { get; set; }

        [Required]
        [StringLength(100)]
        public string ReviewerName { get; set; } = string.Empty;

        [Required]
        [StringLength(2000)]
        public string Comment { get; set; } = string.Empty;
        public Movie Movie { get; set; } = null!;
        public int MovieId { get; set; }
    }
}
