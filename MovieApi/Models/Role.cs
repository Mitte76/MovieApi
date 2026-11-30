using System.ComponentModel.DataAnnotations;

namespace MovieApi.Models
{
    public class Role
    {
        public int Id { get; set; }
        public int MovieId { get; set; }
        public Movie Movie { get; set; } = null!;

        public int ActorId { get; set; }
        public Actor Actor { get; set; } = null!;

        [StringLength(100)]
        public string? CharacterName { get; set; }
    }
}
