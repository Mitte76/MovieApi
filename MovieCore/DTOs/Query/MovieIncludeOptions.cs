namespace MovieCore.DTOs.Query
{
    /// <summary>Specifies which related movie data to include in a response.</summary>
    public class MovieIncludeOptions
    {
        /// <summary>Gets or sets whether to include movie details.</summary>
        public bool ShowDetails { get; set; }

        /// <summary>Gets or sets whether to include reviews.</summary>
        public bool ShowReviews { get; set; }

        /// <summary>Gets or sets whether to include actors.</summary>
        public bool ShowActors { get; set; }

        /// <summary>Gets or sets whether to include actor roles.</summary>
        public bool ShowRoles { get; set; }

        /// <summary>Gets or sets whether to include genres.</summary>
        public bool ShowGenre { get; set; }

        /// <summary>Gets or sets whether to include all related data.</summary>
        public bool ShowAll { get; set; }
    }
}
