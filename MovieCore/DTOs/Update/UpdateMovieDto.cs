using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace MovieCore.DTOs.Update
{
    public class UpdateMovieDto
    {
        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        [JsonRequired]
        public DateOnly ReleaseDate { get; set; }

        [Required]
        [StringLength(20)]
        public string Duration { get; set; } = string.Empty;

        public ICollection<int> GenreIds { get; set; } = [];
        public ICollection<int> ActorIds { get; set; } = [];
        public UpdateMovieDetailsDto? Details { get; set; }
    }
}
