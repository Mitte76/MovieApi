using Asp.Versioning;
using Asp.Versioning.ApiExplorer;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using MovieCore.DomainContracts;
using MovieData;
using MovieData.Repositories;
using MovieServiceContracts;
using MovieServices;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace MovieApi
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services.AddDbContext<MovieApiContext>(options =>
                options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"))
            );

            builder.Services.AddControllers(options => options.ReturnHttpNotAcceptable = true)
                .AddApplicationPart(typeof(MovieApi.Controllers.v1.MoviesController).Assembly);

            builder
                .Services.AddApiVersioning(options =>
                {
                    options.DefaultApiVersion = new ApiVersion(1, 0);
                    options.AssumeDefaultVersionWhenUnspecified = true;
                    options.ReportApiVersions = true;
                    options.ApiVersionReader = new UrlSegmentApiVersionReader();
                })
                .AddMvc()
                .AddApiExplorer(options =>
                {
                    options.GroupNameFormat = "'v'VVV";
                    options.SubstituteApiVersionInUrl = true;
                });

            // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
            builder.Services.AddOpenApi();
            builder.Services.AddSwaggerGen();
            builder
                .Services.AddOptions<SwaggerGenOptions>()
                .Configure<IApiVersionDescriptionProvider>(
                    (options, provider) =>
                    {
                        foreach (var description in provider.ApiVersionDescriptions)
                        {
                            options.SwaggerDoc(
                                description.GroupName,
                                new OpenApiInfo
                                {
                                    Title = "Movie API",
                                    Version = description.ApiVersion.ToString(),
                                }
                            );
                        }
                    }
                );
            builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
            builder.Services.AddScoped<IServiceManager, ServiceManager>();
            builder.Services.AddHostedService<ReviewCleanupWorker>();

            var app = builder.Build();

            using (var scope = app.Services.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<MovieApiContext>();
                //await context.Database.MigrateAsync();
                await DbSeeder.SeedAsync(context);
            }

            // Configure the HTTP request pipeline.
            app.UseMiddleware<ConcurrencyExceptionMiddleware>();

            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI(options =>
                {
                    var provider =
                        app.Services.GetRequiredService<IApiVersionDescriptionProvider>();
                    foreach (var description in provider.ApiVersionDescriptions)
                    {
                        var label =
                            description.GroupName == "v2"
                                ? "V2 (with pagination)"
                                : description.GroupName.ToUpperInvariant();
                        options.SwaggerEndpoint($"{description.GroupName}/swagger.json", label);
                    }
                });
                app.MapOpenApi();
            }

            app.UseHttpsRedirection();

            app.UseAuthorization();

            app.MapControllers();

            app.Run();
        }
    }
}
