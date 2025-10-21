using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CineShelf.Application.Abstractions;

namespace CineShelf.Application.Services;

public sealed class GenreService
{
    private readonly IMovieRepository _movies;

    public GenreService(IMovieRepository movies)
    {
        _movies = movies;
    }

    public async Task<IReadOnlyList<string>> GetAllAsync(CancellationToken ct = default)
    {
        var list = await _movies.GetAllAsync(ct);
        return list
            .Select(m => m.Genre)
            .Where(g => !string.IsNullOrWhiteSpace(g))
            .Select(g => g!.Trim())
            .Distinct(StringComparer.CurrentCultureIgnoreCase)
            .OrderBy(g => g, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    public async Task AssignToMovieAsync(int movieId, string? genre, CancellationToken ct = default)
    {
        var movie = await _movies.GetByIdAsync(movieId, ct)
                    ?? throw new KeyNotFoundException($"Movie Id={movieId} not found.");
        movie.Genre = string.IsNullOrWhiteSpace(genre) ? null : genre.Trim();
        await _movies.UpdateAsync(movie, ct);
    }

    public async Task<int> RenameAsync(string oldName, string newName, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(oldName)) throw new ArgumentException("Old name is required.", nameof(oldName));
        if (string.IsNullOrWhiteSpace(newName)) throw new ArgumentException("New name is required.", nameof(newName));

        var oldNorm = oldName.Trim();
        var newNorm = newName.Trim();

        var all = await _movies.GetAllAsync(ct);
        var affected = all.Where(m => string.Equals(m.Genre, oldNorm, StringComparison.CurrentCultureIgnoreCase)).ToList();

        foreach (var m in affected)
        {
            m.Genre = newNorm;
            await _movies.UpdateAsync(m, ct);
        }

        return affected.Count;
    }

    public async Task<int> DeleteAsync(string name, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name is required.", nameof(name));
        var norm = name.Trim();

        var all = await _movies.GetAllAsync(ct);
        var affected = all.Where(m => string.Equals(m.Genre, norm, StringComparison.CurrentCultureIgnoreCase)).ToList();

        foreach (var m in affected)
        {
            m.Genre = null;
            await _movies.UpdateAsync(m, ct);
        }

        return affected.Count;
    }
}