using System.ComponentModel.DataAnnotations;

namespace MovieCore.Models
{
    /// <summary>Represents an actor appearing in movies.</summary>
    public class Actor
    {
        /// <summary>Gets or sets the actor ID.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the actor's four-digit birth year.</summary>
        [Required]
        [RegularExpression(
            @"^\d{4}$",
            ErrorMessage = "Birth year must contain exactly four digits."
        )]
        public string BirthYear { get; set; } = string.Empty;

        /// <summary>Gets or sets the actor's name.</summary>
        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the actor's movie associations.</summary>
        public ICollection<MovieActor> MovieActors { get; set; } = [];
    }
}
