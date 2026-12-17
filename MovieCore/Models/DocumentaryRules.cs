namespace MovieCore.Models
{
    public static class DocumentaryRules
    {
        public const int MaximumActors = 10;
        public const long MaximumBudget = 1_000_000;

        public static bool IsDocumentary(string name) =>
            string.Equals(name.Trim(), "Documentary", StringComparison.OrdinalIgnoreCase);

        public static bool IsDocumentary(IEnumerable<Genre> genres) =>
            genres.Any(genre => IsDocumentary(genre.GenreName));
    }
}
