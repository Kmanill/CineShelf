using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CineShelf.Application.Abstractions;
using CineShelf.Domain.Enums;
using CineShelf.Domain.Models;

namespace CineShelf.Application.Services;

public sealed class MovieRatingsService
{
    private readonly IMovieRepository _movies;

    public MovieRatingsService(IMovieRepository movies)
    {
        _movies = movies;
    }

    public async Task<IReadOnlyList<MovieExternalRating>> GetAsync(int movieId, CancellationToken ct = default)
    {
        var movie = await _movies.GetByIdAsync(movieId, ct)
                    ?? throw new KeyNotFoundException($"Movie Id={movieId} not found.");
        return movie.ExternalRatings.OrderBy(r => r.Source).ToList();
    }

    public async Task<MovieExternalRating> UpsertAsync(
        int movieId,
        RatingSource source,
        double? value,
        int? votes,
        DateTime? refreshedAtUtc = null,
        CancellationToken ct = default)
    {
        var movie = await _movies.GetByIdAsync(movieId, ct)
                    ?? throw new KeyNotFoundException($"Movie Id={movieId} not found.");

        var existing = movie.ExternalRatings.FirstOrDefault(r => r.Source == source);
        if (existing == null)
        {
            existing = new MovieExternalRating
            {
                MovieId = movieId,
                Movie = movie,
                Source = source,
                Value = value,
                Votes = votes,
                RefreshedAtUtc = refreshedAtUtc ?? DateTime.UtcNow
            };
            movie.ExternalRatings.Add(existing);
        }
        else
        {
            existing.Value = value;
            existing.Votes = votes;
            existing.RefreshedAtUtc = refreshedAtUtc ?? DateTime.UtcNow;
        }

        await _movies.UpdateAsync(movie, ct);
        return existing;
    }

    public async Task RemoveAsync(int movieId, RatingSource source, CancellationToken ct = default)
    {
        var movie = await _movies.GetByIdAsync(movieId, ct)
                    ?? throw new KeyNotFoundException($"Movie Id={movieId} not found.");

        var existing = movie.ExternalRatings.FirstOrDefault(r => r.Source == source);
        if (existing == null) return;

        movie.ExternalRatings.Remove(existing);
        await _movies.UpdateAsync(movie, ct);
    }
}