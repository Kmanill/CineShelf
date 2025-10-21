using System;
using System.IO;
using CineShelf.Domain.Models;
using CineShelf.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CineShelf.Infrastructure
{
    public sealed class AppDbContext : DbContext
    {
        public DbSet<User> Users => Set<User>();
        public DbSet<Movie> Movies => Set<Movie>();
        public DbSet<Genre> Genres => Set<Genre>();
        public DbSet<MovieGenre> MovieGenres => Set<MovieGenre>();
        public DbSet<MovieExternalRating> ExternalRatings => Set<MovieExternalRating>();
        public DbSet<UserMovie> UserMovies => Set<UserMovie>();

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (optionsBuilder.IsConfigured) return;

            var appDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "CineShelf");
            Directory.CreateDirectory(appDir);

            var dbPath = Path.Combine(appDir, "cine.db");
            optionsBuilder.UseSqlite($"Data Source={dbPath}");
        }

        protected override void OnModelCreating(ModelBuilder b)
        {
            // User
            b.Entity<User>(e =>
            {
                e.ToTable("Users");
                e.HasKey(x => x.Id);
                e.Property(x => x.Username).IsRequired().HasMaxLength(64);
                e.Property(x => x.NormalizedUsername).IsRequired().HasMaxLength(64);
                e.HasIndex(x => x.NormalizedUsername).IsUnique();

                e.Property(x => x.Email).HasMaxLength(128);
                e.Property(x => x.NormalizedEmail).HasMaxLength(128);
                e.HasIndex(x => x.NormalizedEmail);

                e.Property(x => x.PasswordHash).IsRequired();
                e.Property(x => x.PasswordSalt).IsRequired();
                e.Property(x => x.PasswordAlgorithm).HasMaxLength(64);
                e.Property(x => x.CreatedAtUtc).HasDefaultValueSql("CURRENT_TIMESTAMP");

                e.Property(x => x.Role)
                    .HasConversion<int>()
                    .HasDefaultValue(UserRole.Standard)
                    .IsRequired();
            });

            // Movie
            b.Entity<Movie>(e =>
            {
                e.ToTable("Movies");
                e.HasKey(x => x.Id);
                e.Property(x => x.Title).IsRequired().HasMaxLength(256);
                e.Property(x => x.ExternalId).HasMaxLength(64);
                e.HasIndex(x => x.ExternalId);

                e.Property(x => x.Actors).HasMaxLength(512);

                e.Property(x => x.DateAdded)
                 .HasDefaultValueSql("CURRENT_TIMESTAMP")
                 .IsRequired();

                e.HasOne(x => x.PrimaryGenre)
                 .WithMany()
                 .HasForeignKey(x => x.PrimaryGenreId);

                e.Ignore(x => x.Genre);
                e.Ignore(x => x.PersonalRating);
            });

            // Genre
            b.Entity<Genre>(e =>
            {
                e.ToTable("Genres");
                e.HasKey(x => x.Id);
                e.Property(x => x.Name).IsRequired().HasMaxLength(64);
                e.HasIndex(x => x.Name).IsUnique();
            });

            // MovieGenre 
            b.Entity<MovieGenre>(e =>
            {
                e.ToTable("MovieGenres");
                e.HasKey(x => new { x.MovieId, x.GenreId });
                e.HasOne(x => x.Movie).WithMany(m => m.MovieGenres).HasForeignKey(x => x.MovieId);
                e.HasOne(x => x.Genre).WithMany().HasForeignKey(x => x.GenreId);
            });

            // External ratings 
            b.Entity<MovieExternalRating>(e =>
            {
                e.ToTable("MovieExternalRatings");
                e.HasKey(x => new { x.MovieId, x.Source });
                e.HasOne(x => x.Movie).WithMany(m => m.ExternalRatings).HasForeignKey(x => x.MovieId);
            });

            // UserMovie 
            b.Entity<UserMovie>(e =>
            {
                e.ToTable("UserMovies");
                e.HasKey(x => new { x.UserId, x.MovieId });
                e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
                e.HasOne(x => x.Movie).WithMany().HasForeignKey(x => x.MovieId);
                e.Property(x => x.CreatedAtUtc).HasDefaultValueSql("CURRENT_TIMESTAMP");
            });
        }
    }
}