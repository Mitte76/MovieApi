using System.ComponentModel.DataAnnotations;

namespace MovieCore.Models
{
    /// <summary>Represents a movie and its related data.</summary>
    public class Movie
    {
        /// <summary>Gets or sets the movie ID.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the earliest known release date.</summary>
        public DateOnly ReleaseDate { get; set; }

        /// <summary>Gets or sets the movie duration.</summary>
        [Required]
        [StringLength(20)]
        public string Duration { get; set; } = string.Empty;

        /// <summary>Gets or sets the movie title.</summary>
        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the movie's genres.</summary>
        public ICollection<Genre> Genres { get; set; } = [];

        /// <summary>Gets or sets the optional movie details.</summary>
        public MovieDetails? Details { get; set; }

        /// <summary>Gets or sets the movie's reviews.</summary>
        public ICollection<Review> Reviews { get; set; } = [];

        /// <summary>Gets or sets the movie's actor associations.</summary>
        public ICollection<MovieActor> MovieActors { get; set; } = [];
    }
}
