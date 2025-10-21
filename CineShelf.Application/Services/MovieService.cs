using CineShelf.Application.Abstractions;
using CineShelf.Domain.Enums;
using CineShelf.Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace CineShelf.Application.Services;

public class MovieService
{
    private readonly IMovieRepository _movies;

    public MovieService(IMovieRepository movies)
    {
        _movies = movies;
    }

    public Task<IReadOnlyList<Movie>> GetAllAsync(CancellationToken ct = default)
        => _movies.GetAllAsync(ct);

    public Task<Movie?> GetByIdAsync(int id, CancellationToken ct = default)
        => _movies.GetByIdAsync(id, ct);

    public async Task<Movie> AddAsync(Movie movie, CancellationToken ct = default)
    {
        ValidateMovie(movie);
        return await _movies.AddAsync(movie, ct);
    }

    public async Task UpdateAsync(Movie movie, CancellationToken ct = default)
    {
        if (movie.Id <= 0) throw new InvalidOperationException("Movie.Id must be set for update.");
        ValidateMovie(movie);
        await _movies.UpdateAsync(movie, ct);
    }

    public Task DeleteAsync(int id, CancellationToken ct = default)
        => _movies.DeleteAsync(id, ct);

    public Task<IReadOnlyList<Movie>> SearchByTitleAsync(string titleContains, CancellationToken ct = default)
        => _movies.QueryAsync(new MovieQuery { TitleContains = titleContains }, ct);

    public Task<IReadOnlyList<Movie>> FilterAsync(
        string? genre = null,
        int? year = null,
        int? minPersonalRating = null,
        int? maxPersonalRating = null,
        CancellationToken ct = default)
        => _movies.QueryAsync(new MovieQuery
        {
            Genre = genre,
            Year = year,
            MinPersonalRating = minPersonalRating,
            MaxPersonalRating = maxPersonalRating
        }, ct);

    public async Task<IReadOnlyList<Movie>> GetAllSortedAsync(MovieSort sort, SortDirection direction = SortDirection.Asc, CancellationToken ct = default)
    {
        var list = await _movies.GetAllAsync(ct);
        return ApplySort(list, sort, direction).ToList();
    }

    public async Task<IReadOnlyList<Movie>> FilterAndSortAsync(MovieQuery query, MovieSort sort, SortDirection direction = SortDirection.Asc, CancellationToken ct = default)
    {
        var list = await _movies.QueryAsync(query, ct);
        return ApplySort(list, sort, direction).ToList();
    }

    public async Task<IReadOnlyList<Movie>> FilterAndSortAsync(MovieQuery query, string sortExpr, CancellationToken ct = default)
    {
        var (sort, direction) = ParseSort(sortExpr);
        return await FilterAndSortAsync(query, sort, direction, ct);
    }

    private static (MovieSort sort, SortDirection dir) ParseSort(string sortExpr)
    {
        if (string.IsNullOrWhiteSpace(sortExpr))
            return (MovieSort.Title, SortDirection.Asc);

        var parts = sortExpr.Split(':', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var key = parts[0].ToLowerInvariant();
        var dir = parts.Length > 1 && parts[1].Equals("desc", StringComparison.OrdinalIgnoreCase)
            ? SortDirection.Desc
            : SortDirection.Asc;

        var sort = key switch
        {
            "title" => MovieSort.Title,
            "year" => MovieSort.Year,
            "genre" => MovieSort.Genre,
            "personalrating" or "rating" => MovieSort.PersonalRating,
            "ratingaverage" or "avg" or "average" => MovieSort.RatingAverage,
            _ => MovieSort.Title
        };

        return (sort, dir);
    }

    private static IEnumerable<Movie> ApplySort(IEnumerable<Movie> source, MovieSort sort, SortDirection dir)
    {
        bool desc = dir == SortDirection.Desc;

        string KeyGenre(Movie m) =>
            (m.Genre ?? m.PrimaryGenre?.Name ?? string.Empty).Trim();

        int Personal(Movie m) => m.PersonalRating ?? int.MinValue;
        double Average(Movie m) => m.RatingAverage ?? double.MinValue;

        IOrderedEnumerable<Movie> ordered = sort switch
        {
            MovieSort.Title => desc
                ? source.OrderByDescending(m => m.Title ?? string.Empty, StringComparer.CurrentCultureIgnoreCase)
                : source.OrderBy(m => m.Title ?? string.Empty, StringComparer.CurrentCultureIgnoreCase),

            MovieSort.Year => desc
                ? source.OrderByDescending(m => m.Year ?? int.MinValue)
                : source.OrderBy(m => m.Year ?? int.MaxValue),

            MovieSort.Genre => desc
                ? source.OrderByDescending(KeyGenre, StringComparer.CurrentCultureIgnoreCase)
                : source.OrderBy(KeyGenre, StringComparer.CurrentCultureIgnoreCase),

            MovieSort.PersonalRating => desc
                ? source.OrderByDescending(Personal)
                : source.OrderBy(Personal),

            MovieSort.RatingAverage => desc
                ? source.OrderByDescending(Average)
                : source.OrderBy(Average),

            _ => desc
                ? source.OrderByDescending(m => m.Title ?? string.Empty, StringComparer.CurrentCultureIgnoreCase)
                : source.OrderBy(m => m.Title ?? string.Empty, StringComparer.CurrentCultureIgnoreCase)
        };

        return ordered.ThenBy(m => m.Title ?? string.Empty, StringComparer.CurrentCultureIgnoreCase)
                      .ThenBy(m => m.Id);
    }

    public async Task SetPersonalRatingAsync(int movieId, int? rating, CancellationToken ct = default)
    {
        if (rating is < 0 or > 10)
            throw new ArgumentOutOfRangeException(nameof(rating), "Rating must be between 0 and 10.");

        var movie = await _movies.GetByIdAsync(movieId, ct)
                    ?? throw new KeyNotFoundException($"Movie Id={movieId} not found.");

        movie.PersonalRating = rating;
        await _movies.UpdateAsync(movie, ct);
    }

    public async Task AssignGenreAsync(int movieId, string? genre, CancellationToken ct = default)
    {
        var movie = await _movies.GetByIdAsync(movieId, ct)
                    ?? throw new KeyNotFoundException($"Movie Id={movieId} not found.");

        movie.Genre = string.IsNullOrWhiteSpace(genre) ? null : genre.Trim();
        await _movies.UpdateAsync(movie, ct);
    }

    public async Task SetPosterPathAsync(int movieId, string? posterPath, CancellationToken ct = default)
    {
        var movie = await _movies.GetByIdAsync(movieId, ct)
                    ?? throw new KeyNotFoundException($"Movie Id={movieId} not found.");

        movie.PosterPath = posterPath;
        await _movies.UpdateAsync(movie, ct);
    }

    public async Task UpdateBasicInfoAsync(
        int movieId,
        string title,
        int? year,
        string? director,
        string? actors,
        string? description,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Title is required.", nameof(title));

        var movie = await _movies.GetByIdAsync(movieId, ct)
                    ?? throw new KeyNotFoundException($"Movie Id={movieId} not found.");

        movie.Title = title.Trim();
        movie.Year = year;
        movie.Director = director;
        movie.Actors = actors;
        movie.Description = description;

        await _movies.UpdateAsync(movie, ct);
    }

    private static void ValidateMovie(Movie movie)
    {
        if (string.IsNullOrWhiteSpace(movie.Title))
            throw new ArgumentException("Title is required.", nameof(movie.Title));

        if (movie.PersonalRating is < 0 or > 10)
            throw new ArgumentOutOfRangeException(nameof(movie.PersonalRating), "Personal rating must be 0..10.");

        movie.Title = movie.Title.Trim();
        if (!string.IsNullOrWhiteSpace(movie.Genre))
            movie.Genre = movie.Genre!.Trim();
        if (!string.IsNullOrWhiteSpace(movie.Director))
            movie.Director = movie.Director!.Trim();
    }
}