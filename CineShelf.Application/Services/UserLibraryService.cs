using CineShelf.Application.Abstractions;
using CineShelf.Domain.Enums;
using CineShelf.Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace CineShelf.Application.Services;

public sealed class UserLibraryService
{
    private readonly IUserLibraryRepository _library;
    private readonly IMovieRepository _movies;
    private readonly IGenreRepository? _genres; 

    public UserLibraryService(IUserLibraryRepository library, IMovieRepository movies, IGenreRepository? genres = null)
    {
        _library = library;
        _movies = movies;
        _genres = genres;
    }

    private async Task EnsureMovieExistsAsync(Movie movie, CancellationToken ct)
    {
        var m = await _movies.GetByIdAsync(movie.Id, ct);
        if (m == null)
        {
            if (string.IsNullOrWhiteSpace(movie.Title))
                throw new Exception("Movie must have a Title.");

            if (movie.PrimaryGenreId.HasValue && _genres != null)
            {
                var genre = await _genres.GetByIdAsync(movie.PrimaryGenreId.Value, ct);
                if (genre == null && !string.IsNullOrWhiteSpace(movie.PrimaryGenre?.Name))
                {
                    genre = await _genres.AddAsync(new Genre { Name = movie.PrimaryGenre.Name }, ct);
                    movie.PrimaryGenreId = genre.Id;
                    movie.PrimaryGenre = genre;
                }
            }


            await _movies.AddAsync(movie, ct);

            m = await _movies.GetByIdAsync(movie.Id, ct);
            if (m == null)
                throw new Exception("Movie insert failed.");
        }
    }

    public async Task<UserMovie> AddOrUpdateAsync(
        int userId,
        Movie movie,
        UserMovieStatus status,
        int? rating = null,
        string? notes = null,
        string? tags = null,
        DateTime? completedAtUtc = null,
        CancellationToken ct = default)
    {
        await EnsureMovieExistsAsync(movie, ct);

        var entry = await _library.GetAsync(userId, movie.Id, ct);
        var now = DateTime.UtcNow;

        if (entry == null)
        {
            entry = new UserMovie
            {
                UserId = userId,
                MovieId = movie.Id,
                Status = status,
                Rating = rating,
                Notes = notes,
                Tags = tags,
                CreatedAtUtc = now,
                UpdatedAtUtc = now,
                CompletedAtUtc = completedAtUtc
            };
            return await _library.AddAsync(entry, ct);
        }
        else
        {
            entry.Status = status;
            entry.Rating = rating;
            entry.Notes = notes;
            entry.Tags = tags;
            entry.UpdatedAtUtc = now;
            entry.CompletedAtUtc = completedAtUtc;
            await _library.UpdateAsync(entry, ct);
            return entry;
        }
    }

    public async Task SetStatusAsync(int userId, Movie movie, UserMovieStatus status, CancellationToken ct = default)
    {
        await EnsureMovieExistsAsync(movie, ct);

        var entry = await _library.GetAsync(userId, movie.Id, ct);
        if (entry == null)
        {
            await AddOrUpdateAsync(userId, movie, status, null, null, null, null, ct);
            return;
        }
        entry.Status = status;
        entry.UpdatedAtUtc = DateTime.UtcNow;
        await _library.UpdateAsync(entry, ct);
    }

    public async Task SetUserRatingAsync(int userId, Movie movie, int? rating, CancellationToken ct = default)
    {
        if (rating is < 0 or > 10)
            throw new ArgumentOutOfRangeException(nameof(rating), "Rating must be between 0 and 10.");

        await EnsureMovieExistsAsync(movie, ct);

        var entry = await _library.GetAsync(userId, movie.Id, ct);
        if (entry == null)
        {
            await AddOrUpdateAsync(userId, movie, UserMovieStatus.Planned, rating, null, null, null, ct);
            return;
        }
        entry.Rating = rating;
        entry.UpdatedAtUtc = DateTime.UtcNow;
        await _library.UpdateAsync(entry, ct);
    }

    public async Task SetNotesTagsAsync(int userId, Movie movie, string? notes, string? tags, CancellationToken ct = default)
    {
        await EnsureMovieExistsAsync(movie, ct);

        var entry = await _library.GetAsync(userId, movie.Id, ct);
        if (entry == null)
        {
            await AddOrUpdateAsync(userId, movie, UserMovieStatus.Planned, null, notes, tags, null, ct);
            return;
        }
        entry.Notes = notes;
        entry.Tags = tags;
        entry.UpdatedAtUtc = DateTime.UtcNow;
        await _library.UpdateAsync(entry, ct);
    }

    public Task RemoveAsync(int userId, int movieId, CancellationToken ct = default)
        => _library.DeleteAsync(userId, movieId, ct);

    public async Task<IReadOnlyList<UserMovie>> GetForUserAsync(
        int userId,
        UserMovieStatus? status = null,
        int? minRating = null,
        int? maxRating = null,
        string? titleContains = null,
        CancellationToken ct = default)
    {
        var entries = await _library.GetByUserAsync(userId, ct);

        IEnumerable<UserMovie> q = entries;

        if (status.HasValue)
            q = q.Where(e => e.Status == status.Value);

        if (minRating.HasValue)
            q = q.Where(e => (e.Rating ?? int.MinValue) >= minRating.Value);

        if (maxRating.HasValue)
            q = q.Where(e => (e.Rating ?? int.MaxValue) <= maxRating.Value);

        if (!string.IsNullOrWhiteSpace(titleContains))
        {
            var norm = titleContains.Trim();
            q = q.Where(e => e.Movie?.Title?.Contains(norm, StringComparison.CurrentCultureIgnoreCase) == true);
        }

        return q.OrderByDescending(e => e.UpdatedAtUtc ?? e.CreatedAtUtc)
                .ThenBy(e => e.Movie?.Title ?? string.Empty, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
    }

    public async Task<UserLibraryStats> GetStatsAsync(int userId, CancellationToken ct = default)
    {
        var entries = await _library.GetByUserAsync(userId, ct);

        var byStatus = entries
            .GroupBy(e => e.Status)
            .ToDictionary(g => g.Key, g => g.Count());

        var ratings = entries.Where(e => e.Rating.HasValue).Select(e => e.Rating!.Value).ToList();
        double? avg = ratings.Count > 0 ? ratings.Average() : null;

        return new UserLibraryStats
        {
            Total = entries.Count,
            ByStatus = byStatus,
            AverageUserRating = avg
        };
    }
}

public sealed class UserLibraryStats
{
    public int Total { get; set; }
    public Dictionary<UserMovieStatus, int> ByStatus { get; set; } = new();
    public double? AverageUserRating { get; set; }
}