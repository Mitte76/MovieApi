using System.ComponentModel.DataAnnotations;
using MovieApi.DTOs.Read;

namespace MovieApi.DTOs.Create
{
    public class MovieCreateDto
    {
        [Required]
        public string Title { get; set; } = string.Empty;

        [Required]
        public string Year { get; set; } = string.Empty;

        [Required]
        public string Duration { get; set; } = string.Empty;

        public ICollection<int> GenreIds { get; set; } = [];
        public ICollection<int> ActorIds { get; set; } = [];
        public ICollection<ReviewCreateDto> Reviews { get; set; } = [];
        public DetailsDto? Details { get; set; }
    }
}
