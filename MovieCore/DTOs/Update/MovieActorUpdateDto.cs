using System.ComponentModel.DataAnnotations;

namespace MovieCore.DTOs.Update
{
    /// <summary>Provides the updated role for a movie-actor association.</summary>
    public class MovieActorUpdateDto
    {
        /// <summary>Gets or sets the actor's role in the movie.</summary>
        [Required]
        [StringLength(100)]
        public string Role { get; set; } = string.Empty;
    }
}
