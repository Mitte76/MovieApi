using System.ComponentModel.DataAnnotations;

namespace MovieCore.DTOs.Update
{
    public class ActorUpdateDto
    {
        [Required]
        [RegularExpression(
            @"^\d{4}$",
            ErrorMessage = "Birth year must contain exactly four digits."
        )]
        public string BirthYear { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;
    }
}
