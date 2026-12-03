using System.Text.Json.Serialization;

namespace MovieCore.DTOs.Read
{
    public class ActorDetailedDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string BirthYear { get; set; } = string.Empty;

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public ICollection<MovieDto>? Movies { get; set; }
    }
}
