using System.Threading;
using System.Threading.Tasks;
using CineShelf.Application.Abstractions;
using CineShelf.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace CineShelf.Infrastructure.Repositories;

public sealed class EfUserRepository : IUserRepository
{
    private readonly AppDbContext _db;
    public EfUserRepository(AppDbContext db) => _db = db;

    public Task<User?> GetByIdAsync(int id, CancellationToken ct = default)
        => _db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);

    public async Task<User> AddAsync(User user, CancellationToken ct = default)
    {
        await _db.Users.AddAsync(user, ct);
        await _db.SaveChangesAsync(ct);
        return user;
    }

    public async Task UpdateAsync(User user, CancellationToken ct = default)
    {
        _db.Users.Update(user);
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);
        if (entity is null) return;
        _db.Users.Remove(entity);
        await _db.SaveChangesAsync(ct);
    }

    public Task<bool> ExistsByUsernameOrEmailAsync(string normalizedUsername, string? normalizedEmail, CancellationToken ct = default)
        => _db.Users.AnyAsync(u => u.NormalizedUsername == normalizedUsername
                                   || (normalizedEmail != null && u.NormalizedEmail == normalizedEmail), ct);

    public Task<User?> GetByUsernameOrEmailAsync(string normalizedKey, CancellationToken ct = default)
        => _db.Users.FirstOrDefaultAsync(u => u.NormalizedUsername == normalizedKey || u.NormalizedEmail == normalizedKey, ct);
}