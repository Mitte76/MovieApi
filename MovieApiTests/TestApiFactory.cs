using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using MovieApi;

namespace MovieApiTests
{
    public class TestApiFactory
    {
        public static WebApplicationFactory<Program> CreateFactory(string connectionString)
        {
            return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration(
                    (context, config) =>
                    {
                        config.AddInMemoryCollection(
                            new Dictionary<string, string?>
                            {
                                ["ConnectionStrings:DefaultConnection"] = connectionString,
                            }
                        );
                    }
                );
            });
        }
    }
}
