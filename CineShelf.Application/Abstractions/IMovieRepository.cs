using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CineShelf.Domain.Models;

namespace CineShelf.Application.Abstractions;

public interface IMovieRepository
{
    Task<IReadOnlyList<Movie>> GetAllAsync(CancellationToken ct = default);
    Task<Movie?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<Movie> AddAsync(Movie movie, CancellationToken ct = default);
    Task UpdateAsync(Movie movie, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<Movie>> QueryAsync(MovieQuery query, CancellationToken ct = default);
}