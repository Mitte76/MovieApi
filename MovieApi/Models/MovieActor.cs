using System.ComponentModel.DataAnnotations;

namespace MovieApi.Models
{
    public class MovieActor
    {
        public int MovieId { get; set; }
        public Movie Movie { get; set; } = null!;

        public int ActorId { get; set; }
        public Actor Actor { get; set; } = null!;

        [Required]
        [StringLength(100)]
        public string CharacterName { get; set; } = string.Empty;
    }
}
