using System.ComponentModel.DataAnnotations;

namespace MovieCore.DTOs.Create
{
    public class MovieActorCreateDto
    {
        [Range(1, int.MaxValue)]
        public int ActorId { get; set; }

        [Required]
        [StringLength(100)]
        public string Role { get; set; } = string.Empty;
    }
}
