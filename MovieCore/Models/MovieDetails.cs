using System.ComponentModel.DataAnnotations;

namespace MovieCore.Models
{
    public class MovieDetails
    {
        public int Id { get; set; }
        public int MovieId { get; set; }
        public Movie Movie { get; set; } = null!;

        public long? BudgetMin { get; set; }
        public long? BudgetMax { get; set; }

        [Required]
        [StringLength(2000)]
        public string Synopsis { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string Language { get; set; } = string.Empty;
    }
}
