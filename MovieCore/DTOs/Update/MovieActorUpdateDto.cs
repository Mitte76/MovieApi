using System.ComponentModel.DataAnnotations;

namespace MovieCore.DTOs.Update
{
    public class MovieActorUpdateDto
    {
        [Required]
        [StringLength(100)]
        public string Role { get; set; } = string.Empty;
    }
}
