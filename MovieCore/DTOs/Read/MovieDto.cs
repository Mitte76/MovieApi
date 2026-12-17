using System.ComponentModel.DataAnnotations;

namespace MovieCore.DTOs.Read
{
    public class MovieDto
    {
        public int Id { get; set; }
        public DateOnly ReleaseDate { get; set; }
        public string Duration { get; set; } = string.Empty;

        [Required]
        public string Title { get; set; } = string.Empty;
        public ICollection<GenreDto> Genres { get; set; } = [];
    }
}
