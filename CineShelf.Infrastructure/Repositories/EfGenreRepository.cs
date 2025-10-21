using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CineShelf.Application.Abstractions;
using CineShelf.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace CineShelf.Infrastructure.Repositories
{
    public sealed class EfGenreRepository : IGenreRepository
    {
        private readonly AppDbContext _db;
        public EfGenreRepository(AppDbContext db) => _db = db;

        public async Task<IReadOnlyList<Genre>> GetAllAsync(CancellationToken ct = default)
            => await _db.Genres
                .OrderBy(g => g.Name)
                .ToListAsync(ct);

        public Task<Genre?> GetByIdAsync(int id, CancellationToken ct = default)
            => _db.Genres.FirstOrDefaultAsync(g => g.Id == id, ct);

        public Task<Genre?> GetByNameAsync(string name, CancellationToken ct = default)
            => _db.Genres.FirstOrDefaultAsync(g => g.Name == name, ct);

        public async Task<Genre> AddAsync(Genre genre, CancellationToken ct = default)
        {
            await _db.Genres.AddAsync(genre, ct);
            await _db.SaveChangesAsync(ct);
            return genre;
        }

        public async Task UpdateAsync(Genre genre, CancellationToken ct = default)
        {
            _db.Genres.Update(genre);
            await _db.SaveChangesAsync(ct);
        }

        public async Task DeleteAsync(int id, CancellationToken ct = default)
        {
            var entity = await _db.Genres.FirstOrDefaultAsync(g => g.Id == id, ct);
            if (entity is null) return;
            _db.Genres.Remove(entity);
            await _db.SaveChangesAsync(ct);
        }
    }
}