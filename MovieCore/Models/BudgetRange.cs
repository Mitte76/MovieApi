namespace MovieCore.Models
{
    /// <summary>Provides validation for optional movie budget ranges.</summary>
    public static class BudgetRange
    {
        /// <summary>Validates that both budget limits are supplied together and form a non-negative range.</summary>
        /// <param name="minimum">The optional minimum budget in whole US dollars.</param>
        /// <param name="maximum">The optional maximum budget in whole US dollars.</param>
        /// <returns>An error message if the range is invalid; otherwise, null.</returns>
        public static string? Validate(long? minimum, long? maximum)
        {
            if (minimum is null && maximum is null)
            {
                return null;
            }

            if (minimum is null || maximum is null)
            {
                return "Both budget limits must be supplied, or both must be null.";
            }

            if (minimum < 0 || maximum < 0)
            {
                return "Budget limits cannot be negative.";
            }

            return minimum > maximum ? "The minimum budget cannot exceed the maximum budget." : null;
        }
    }
}
