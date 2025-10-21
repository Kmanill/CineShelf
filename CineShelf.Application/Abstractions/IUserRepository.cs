using System.Threading;
using System.Threading.Tasks;
using CineShelf.Domain.Models;

namespace CineShelf.Application.Abstractions;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<User> AddAsync(User user, CancellationToken ct = default);
    Task UpdateAsync(User user, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);

    Task<bool> ExistsByUsernameOrEmailAsync(string normalizedUsername, string? normalizedEmail, CancellationToken ct = default);
    Task<User?> GetByUsernameOrEmailAsync(string normalizedKey, CancellationToken ct = default);
}