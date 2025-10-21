using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CineShelf.Domain.Models;

namespace CineShelf.Application.Abstractions;

public interface IUserLibraryRepository
{
    Task<UserMovie?> GetAsync(int userId, int movieId, CancellationToken ct = default);
    Task<IReadOnlyList<UserMovie>> GetByUserAsync(int userId, CancellationToken ct = default);
    Task<UserMovie> AddAsync(UserMovie entry, CancellationToken ct = default);
    Task UpdateAsync(UserMovie entry, CancellationToken ct = default);
    Task DeleteAsync(int userId, int movieId, CancellationToken ct = default);
}