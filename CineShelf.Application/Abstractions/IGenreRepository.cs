using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CineShelf.Domain.Models;

namespace CineShelf.Application.Abstractions
{
    public interface IGenreRepository
    {
        Task<IReadOnlyList<Genre>> GetAllAsync(CancellationToken ct = default);
        Task<Genre?> GetByIdAsync(int id, CancellationToken ct = default);
        Task<Genre?> GetByNameAsync(string name, CancellationToken ct = default);
        Task<Genre> AddAsync(Genre genre, CancellationToken ct = default);
        Task UpdateAsync(Genre genre, CancellationToken ct = default);
        Task DeleteAsync(int id, CancellationToken ct = default);
    }
}