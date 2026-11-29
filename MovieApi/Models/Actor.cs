using System.ComponentModel.DataAnnotations;

namespace MovieApi.Models
{
    public class Actor
    {
        public int Id { get; set; }

        [Required]
        [RegularExpression(
            @"^\d{4}$",
            ErrorMessage = "Birth year must contain exactly four digits."
        )]
        public string BirthYear { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        public ICollection<Movie> Movies { get; set; } = new List<Movie>();
        //public ICollection<MovieActor> MovieRoles { get; set; } = [];
    }
}
