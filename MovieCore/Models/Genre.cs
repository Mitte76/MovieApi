using System.ComponentModel.DataAnnotations;

namespace MovieCore.Models
{
    public class Genre
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string GenreName { get; set; } = string.Empty;

        public ICollection<Movie> Movies { get; set; } = [];
    }
}
