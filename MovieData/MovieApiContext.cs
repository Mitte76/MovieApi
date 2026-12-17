using Microsoft.EntityFrameworkCore;
using MovieCore.Models;

namespace MovieData
{
    public class MovieApiContext(DbContextOptions<MovieApiContext> options) : DbContext(options)
    {
        public DbSet<Review> Reviews { get; set; } = default!;
        public DbSet<Actor> Actors { get; set; } = default!;
        public DbSet<Movie> Movies { get; set; }
        public DbSet<MovieActor> MovieActors { get; set; } = default!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Genre>(entity =>
            {
                entity.Property(genre => genre.GenreName).HasMaxLength(50);
                entity.HasIndex(genre => genre.GenreName).IsUnique();
            });

            modelBuilder.Entity<Movie>().Property(x => x.Title).HasMaxLength(200);
            modelBuilder.Entity<Movie>().Property<string>("NormalizedTitle")
                .HasMaxLength(200)
                .HasComputedColumnSql("LTRIM(RTRIM([Title])) COLLATE Latin1_General_100_CI_AS_SC", stored: true);
            modelBuilder.Entity<Movie>().HasIndex("NormalizedTitle").IsUnique().HasFilter(null);

            modelBuilder.Entity<MovieDetails>().Property(x => x.Language).HasMaxLength(50);

            modelBuilder.Entity<MovieDetails>().Property(x => x.Synopsis).HasMaxLength(2000);

            modelBuilder.Entity<MovieDetails>().ToTable(t => t.HasCheckConstraint(
                "CK_MovieDetails_BudgetRange",
                "([BudgetMin] IS NULL AND [BudgetMax] IS NULL) OR ([BudgetMin] IS NOT NULL AND [BudgetMax] IS NOT NULL AND [BudgetMin] >= 0 AND [BudgetMax] >= [BudgetMin])"
            ));

            modelBuilder.Entity<Review>().Property(x => x.ReviewerName).HasMaxLength(100);

            modelBuilder
                .Entity<Review>()
                .ToTable(t =>
                    t.HasCheckConstraint("CK_Review_Rating", "[Rating] >= 1 AND [Rating] <= 5")
                );

            modelBuilder
                .Entity<MovieActor>()
                .HasKey(movieActor => new { movieActor.MovieId, movieActor.ActorId });

            modelBuilder
                .Entity<MovieActor>()
                .Property(movieActor => movieActor.Role)
                .HasMaxLength(100);

            modelBuilder
                .Entity<MovieActor>()
                .HasOne(movieActor => movieActor.Movie)
                .WithMany(movie => movie.MovieActors)
                .HasForeignKey(movieActor => movieActor.MovieId);

            modelBuilder
                .Entity<MovieActor>()
                .HasOne(movieActor => movieActor.Actor)
                .WithMany(actor => actor.MovieActors)
                .HasForeignKey(movieActor => movieActor.ActorId);

            base.OnModelCreating(modelBuilder);
        }
    }
}
