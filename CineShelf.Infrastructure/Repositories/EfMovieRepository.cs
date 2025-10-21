using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CineShelf.Application.Abstractions;
using CineShelf.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace CineShelf.Infrastructure.Repositories
{
    public sealed class EfMovieRepository : IMovieRepository
    {
        private readonly AppDbContext _db;
        public EfMovieRepository(AppDbContext db) => _db = db;

        public async Task<IReadOnlyList<Movie>> GetAllAsync(CancellationToken ct = default)
            => await _db.Movies
                .Include(m => m.PrimaryGenre)
                .Include(m => m.MovieGenres).ThenInclude(mg => mg.Genre) 
                .OrderBy(m => m.Title)
                .ToListAsync(ct);

        public Task<Movie?> GetByIdAsync(int id, CancellationToken ct = default)
            => _db.Movies
                .Include(m => m.PrimaryGenre)
                .Include(m => m.MovieGenres).ThenInclude(mg => mg.Genre) 
                .FirstOrDefaultAsync(m => m.Id == id, ct);

        public async Task<Movie> AddAsync(Movie movie, CancellationToken ct = default)
        {
            await _db.Movies.AddAsync(movie, ct);
            await _db.SaveChangesAsync(ct);
            return movie;
        }

        public async Task UpdateAsync(Movie movie, CancellationToken ct = default)
        {
            _db.Movies.Update(movie);
            await _db.SaveChangesAsync(ct);
        }

        public async Task DeleteAsync(int id, CancellationToken ct = default)
        {
            var entity = await _db.Movies.FirstOrDefaultAsync(m => m.Id == id, ct);
            if (entity is null) return;
            _db.Movies.Remove(entity);
            await _db.SaveChangesAsync(ct);
        }

        public async Task<IReadOnlyList<Movie>> QueryAsync(MovieQuery query, CancellationToken ct = default)
        {
            IQueryable<Movie> q = _db.Movies
                .Include(m => m.PrimaryGenre)
                .Include(m => m.MovieGenres).ThenInclude(mg => mg.Genre); 

            if (!string.IsNullOrWhiteSpace(query.TitleContains))
                q = q.Where(m => m.Title != null && m.Title.Contains(query.TitleContains));

            if (!string.IsNullOrWhiteSpace(query.Genre))
                q = q.Where(m => m.Genre == query.Genre || m.PrimaryGenre.Name == query.Genre);

            if (query.Year.HasValue)
                q = q.Where(m => m.Year == query.Year);

            if (query.MinPersonalRating.HasValue)
                q = q.Where(m => (m.PersonalRating ?? int.MinValue) >= query.MinPersonalRating.Value);

            if (query.MaxPersonalRating.HasValue)
                q = q.Where(m => (m.PersonalRating ?? int.MaxValue) <= query.MaxPersonalRating.Value);

            return await q.OrderBy(m => m.Title).ToListAsync(ct);
        }
    }
}