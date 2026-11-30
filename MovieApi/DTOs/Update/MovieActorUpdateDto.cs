using System.ComponentModel.DataAnnotations;

namespace MovieApi.DTOs.Update
{
    public class MovieActorUpdateDto
    {
        [Required]
        [StringLength(100)]
        public string Role { get; set; } = string.Empty;
    }
}
