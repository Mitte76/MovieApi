using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace MovieCore.DTOs.Update
{
    /// <summary>Provides the values used to replace movie details.</summary>
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public class UpdateMovieDetailsDto
    {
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
