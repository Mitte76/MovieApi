using System.ComponentModel.DataAnnotations;

namespace MovieCore.DTOs.Update
{
    public class UpdateMovieDetailsDto
    {
        [StringLength(100)]
        public string Budget { get; set; } = string.Empty;

        [Required]
        [StringLength(2000)]
        public string Synopsis { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string Language { get; set; } = string.Empty;
    }
}
