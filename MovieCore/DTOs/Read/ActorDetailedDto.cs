using System.Text.Json.Serialization;

namespace MovieCore.DTOs.Read
{
    /// <summary>Represents an actor response with optionally included movies.</summary>
    public class ActorDetailedDto
    {
        /// <summary>Gets or sets the actor ID.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the actor's name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the actor's four-digit birth year.</summary>
        public string BirthYear { get; set; } = string.Empty;

        /// <summary>Gets or sets included movies; omitted when not requested.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public ICollection<MovieDto>? Movies { get; set; }
    }
}
