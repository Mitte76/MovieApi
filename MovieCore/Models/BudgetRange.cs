namespace MovieCore.Models
{
    public static class BudgetRange
    {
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
