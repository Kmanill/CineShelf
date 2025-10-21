using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CineShelf.Domain.Models;

namespace CineShelf.Application.Abstractions;

public interface IExternalMovieCatalog
{
    Task<IReadOnlyList<Movie>> GetPopularAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Movie>> GetTopRatedAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Movie>> SearchMoviesAsync(string query, CancellationToken ct = default);
    Task<IReadOnlyList<Movie>> DiscoverAsync(int? genreId = null, int? year = null, CancellationToken ct = default);
    Task<IReadOnlyDictionary<int, string>> GetGenresAsync(CancellationToken ct = default);
}