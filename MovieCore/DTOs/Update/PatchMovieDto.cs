using System.ComponentModel.DataAnnotations;

namespace MovieCore.DTOs.Update
{
    public class PatchMovieDto
    {
        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        public DateOnly ReleaseDate { get; set; }

        [Required]
        [StringLength(20)]
        public string Duration { get; set; } = string.Empty;

        public UpdateMovieDetailsDto? Details { get; set; }
    }
}
