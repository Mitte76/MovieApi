using System.ComponentModel.DataAnnotations;

namespace MovieCore.Models
{
    /// <summary>Represents an actor's association and optional role in a movie.</summary>
    public class MovieActor
    {
        /// <summary>Gets or sets the associated movie ID.</summary>
        public int MovieId { get; set; }

        /// <summary>Gets or sets the associated movie.</summary>
        public Movie Movie { get; set; } = null!;

        /// <summary>Gets or sets the associated actor ID.</summary>
        public int ActorId { get; set; }

        /// <summary>Gets or sets the associated actor.</summary>
        public Actor Actor { get; set; } = null!;

        /// <summary>Gets or sets the actor's optional role in the movie.</summary>
        [StringLength(100)]
        public string? Role { get; set; }
    }
}
