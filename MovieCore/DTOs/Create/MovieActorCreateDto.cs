using System.ComponentModel.DataAnnotations;

namespace MovieCore.DTOs.Create
{
    /// <summary>Provides the actor and role for a movie association.</summary>
    public class MovieActorCreateDto
    {
        /// <summary>Gets or sets the actor ID.</summary>
        [Range(1, int.MaxValue)]
        public int ActorId { get; set; }

        /// <summary>Gets or sets the actor's role in the movie.</summary>
        [Required]
        [StringLength(100)]
        public string Role { get; set; } = string.Empty;
    }
}
