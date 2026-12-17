using System.ComponentModel.DataAnnotations;

namespace MovieCore.DTOs.Update
{
    /// <summary>Provides the values used to update an actor.</summary>
    public class ActorUpdateDto
    {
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
    }
}
