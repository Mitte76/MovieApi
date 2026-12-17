namespace MovieCore.Models
{
    /// <summary>Defines shared rules and helpers for documentary movies.</summary>
    public static class DocumentaryRules
    {
        /// <summary>The maximum number of distinct actors allowed for a documentary.</summary>
        public const int MaximumActors = 10;

        /// <summary>The maximum documentary budget in whole US dollars.</summary>
        public const long MaximumBudget = 1_000_000;

        /// <summary>Determines whether a genre name represents the documentary genre.</summary>
        /// <param name="name">The genre name to inspect.</param>
        /// <returns>True when the name is Documentary, ignoring surrounding whitespace and case.</returns>
        public static bool IsDocumentary(string name) =>
            string.Equals(name.Trim(), "Documentary", StringComparison.OrdinalIgnoreCase);

        /// <summary>Determines whether a collection contains the documentary genre.</summary>
        /// <param name="genres">The genres to inspect.</param>
        /// <returns>True when any genre is Documentary.</returns>
        public static bool IsDocumentary(IEnumerable<Genre> genres) =>
            genres.Any(genre => IsDocumentary(genre.GenreName));
    }
}
