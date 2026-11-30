using System.ComponentModel.DataAnnotations;

namespace MovieApi.DTOs.Create
{
    public class RoleCreateDto
    {
        [Range(1, int.MaxValue)]
        public int MovieId { get; set; }

        [Range(1, int.MaxValue)]
        public int ActorId { get; set; }

        [StringLength(100)]
        public string? CharacterName { get; set; }
    }
}
