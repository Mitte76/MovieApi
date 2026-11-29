using System.ComponentModel.DataAnnotations;

namespace MovieApi.Models
{
    public class Movie
    {
        public int Id { get; set; }

        [Required]
        [RegularExpression(@"^\d{4}$", ErrorMessage = "Year must contain exactly four digits.")]
        public string Year { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        public string Duration { get; set; } = string.Empty;

        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;
        public ICollection<Genre> Genres { get; set; } = [];
        public MovieDetails? Details { get; set; }
        public ICollection<Review> Reviews { get; set; } = [];

        public ICollection<Actor> Actors { get; set; } = [];
        //public ICollection<MovieActor> Cast { get; set; } = [];
    }
}
