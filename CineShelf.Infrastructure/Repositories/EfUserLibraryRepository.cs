using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CineShelf.Application.Abstractions;
using CineShelf.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace CineShelf.Infrastructure.Repositories;

public sealed class EfUserLibraryRepository : IUserLibraryRepository
{
    private readonly AppDbContext _db;
    public EfUserLibraryRepository(AppDbContext db) => _db = db;

    public Task<UserMovie?> GetAsync(int userId, int movieId, CancellationToken ct = default)
        => _db.UserMovies
              .Include(um => um.Movie)
              .FirstOrDefaultAsync(um => um.UserId == userId && um.MovieId == movieId, ct);

    public async Task<IReadOnlyList<UserMovie>> GetByUserAsync(int userId, CancellationToken ct = default)
        => await _db.UserMovies
            .Include(um => um.Movie)
            .Where(um => um.UserId == userId)
            .OrderByDescending(um => um.UpdatedAtUtc ?? um.CreatedAtUtc)
            .ToListAsync(ct);

    public async Task<UserMovie> AddAsync(UserMovie entry, CancellationToken ct = default)
    {
        _db.UserMovies.Add(entry);
        await _db.SaveChangesAsync(ct);
        return entry;
    }

    public async Task UpdateAsync(UserMovie entry, CancellationToken ct = default)
    {
        _db.UserMovies.Update(entry);
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(int userId, int movieId, CancellationToken ct = default)
    {
        var entity = await _db.UserMovies.FirstOrDefaultAsync(x => x.UserId == userId && x.MovieId == movieId, ct);
        if (entity is null) return;
        _db.UserMovies.Remove(entity);
        await _db.SaveChangesAsync(ct);
    }
}