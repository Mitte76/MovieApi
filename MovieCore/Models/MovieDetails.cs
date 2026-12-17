using System.ComponentModel.DataAnnotations;

namespace MovieCore.Models
{
    /// <summary>Stores optional details associated with a movie.</summary>
    public class MovieDetails
    {
        /// <summary>Gets or sets the details ID.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the associated movie ID.</summary>
        public int MovieId { get; set; }

        /// <summary>Gets or sets the associated movie.</summary>
        public Movie Movie { get; set; } = null!;

        /// <summary>Gets or sets the minimum budget in whole US dollars.</summary>
        public long? BudgetMin { get; set; }

        /// <summary>Gets or sets the maximum budget in whole US dollars.</summary>
        public long? BudgetMax { get; set; }

        /// <summary>Gets or sets the movie synopsis.</summary>
        [Required]
        [StringLength(2000)]
        public string Synopsis { get; set; } = string.Empty;

        /// <summary>Gets or sets the movie language.</summary>
        [Required]
        [StringLength(50)]
        public string Language { get; set; } = string.Empty;
    }
}
