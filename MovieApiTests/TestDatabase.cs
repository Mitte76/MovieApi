using Microsoft.EntityFrameworkCore;
using MovieData;

namespace MovieApiTests
{
    public class TestDatabase
    {
        public static async Task CreateTestDatabaseAsync(string connectionString)
        {
            var options = new DbContextOptionsBuilder<MovieApiContext>()
                .UseSqlServer(connectionString)
                .Options;

            await using var context = new MovieApiContext(options);
            await context.Database.MigrateAsync();
        }

        public static async Task DeleteTestDatabaseAsync(string connectionString)
        {
            var options = new DbContextOptionsBuilder<MovieApiContext>()
                .UseSqlServer(connectionString)
                .Options;

            await using var context = new MovieApiContext(options);
            await context.Database.EnsureDeletedAsync();
        }

        public static string CreateConnectionString()
        {
            var databaseName = $"MovieApiTest_{Guid.NewGuid():N}";

            return $"Server=(localdb)\\MSSQLLocalDB;Database={databaseName};Trusted_Connection=True;TrustServerCertificate=True;";
        }
    }
}
