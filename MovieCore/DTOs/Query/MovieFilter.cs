namespace MovieCore.DTOs.Query
{
    /// <summary>Defines optional filters for movie queries.</summary>
    public class MovieFilter
    {
        /// <summary>Gets or sets the genre name to match.</summary>
        public string? Genre { get; set; }

        /// <summary>Gets or sets the four-digit release year to match.</summary>
        public string? Year { get; set; }

        /// <summary>Gets or sets the actor name to match.</summary>
        public string? Actor { get; set; }
    }
}
