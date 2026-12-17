using System.ComponentModel.DataAnnotations;

namespace MovieCore.Models
{
    public class Movie
    {
        public int Id { get; set; }

        public DateOnly ReleaseDate { get; set; }

        [Required]
        [StringLength(20)]
        public string Duration { get; set; } = string.Empty;

        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;
        public ICollection<Genre> Genres { get; set; } = [];
        public MovieDetails? Details { get; set; }
        public ICollection<Review> Reviews { get; set; } = [];
        public ICollection<MovieActor> MovieActors { get; set; } = [];
    }
}
