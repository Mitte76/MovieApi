using System.ComponentModel.DataAnnotations;

namespace MovieCore.DTOs.Create
{
    public class GenreCreateDto
    {
        [Required]
        [StringLength(50)]
        public string GenreName { get; set; } = string.Empty;
    }
}
