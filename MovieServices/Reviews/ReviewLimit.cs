namespace MovieServices.Reviews
{
    public static class ReviewLimit
    {
        public static int ForMovie(DateOnly releaseDate, DateOnly today)
        {
            return releaseDate.Year <= 9979 && today > releaseDate.AddYears(20) ? 5 : 10;
        }

        public static DateOnly Today(TimeProvider clock) =>
            DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
    }
}
