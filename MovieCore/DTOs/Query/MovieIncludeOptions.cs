namespace MovieCore.DTOs.Query
{
    public class MovieIncludeOptions
    {
        public bool ShowDetails { get; set; }
        public bool ShowReviews { get; set; }
        public bool ShowActors { get; set; }
        public bool ShowRoles { get; set; }
        public bool ShowGenre { get; set; }
        public bool ShowAll { get; set; }
    }
}
