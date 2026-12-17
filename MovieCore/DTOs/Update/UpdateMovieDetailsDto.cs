using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace MovieCore.DTOs.Update
{
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public class UpdateMovieDetailsDto
    {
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
