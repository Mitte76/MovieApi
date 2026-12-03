using System.ComponentModel.DataAnnotations;

namespace MovieCore.Models
{
    public class MovieActor
    {
        public int MovieId { get; set; }
        public Movie Movie { get; set; } = null!;

        public int ActorId { get; set; }
        public Actor Actor { get; set; } = null!;

        [StringLength(100)]
        public string? Role { get; set; }
    }
}
