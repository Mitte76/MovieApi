using System.ComponentModel.DataAnnotations;

namespace MovieCore.DTOs.Read
{
    public class DetailsDto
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
