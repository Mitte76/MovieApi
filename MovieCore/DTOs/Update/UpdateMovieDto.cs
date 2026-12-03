using System.ComponentModel.DataAnnotations;

namespace MovieCore.DTOs.Update
{
    public class UpdateMovieDto
    {
        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [RegularExpression(@"^\d{4}$", ErrorMessage = "Year must contain exactly four digits.")]
        public string Year { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        public string Duration { get; set; } = string.Empty;

        public ICollection<int> GenreIds { get; set; } = [];
        public ICollection<int> ActorIds { get; set; } = [];
        public UpdateMovieDetailsDto? Details { get; set; }
    }
}
