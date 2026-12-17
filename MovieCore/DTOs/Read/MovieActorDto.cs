namespace MovieCore.DTOs.Read
{
    /// <summary>Represents an actor's association with a movie.</summary>
    public class MovieActorDto
    {
        //public int MovieId { get; set; }
        //public int ActorId { get; set; }
        /// <summary>Gets or sets the actor's name.</summary>
        public string ActorName { get; set; } = string.Empty;

        /// <summary>Gets or sets the actor's optional role in the movie.</summary>
        public string? Role { get; set; }
    }
}
