using System.ComponentModel.DataAnnotations;
using MovieCore.DTOs.Read;

namespace MovieCore.DTOs.Create
{
    public class MovieCreateDto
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
        public ICollection<ReviewCreateDto> Reviews { get; set; } = [];
        public DetailsDto? Details { get; set; }
    }
}
