using System;
using System.Threading;
using System.Threading.Tasks;
using CineShelf.Application.Abstractions;
using CineShelf.Domain.Models;

namespace CineShelf.Application.Services;

public sealed class UserService
{
    private readonly IUserRepository _users;

    public UserService(IUserRepository users)
    {
        _users = users;
    }

    public Task<User?> GetByIdAsync(int id, CancellationToken ct = default)
        => _users.GetByIdAsync(id, ct);

    public async Task<User> CreateAsync(User user, CancellationToken ct = default)
    {
        ValidateUser(user);
        user.CreatedAtUtc = DateTime.UtcNow;
        user.NormalizedUsername = Normalize(user.Username);
        user.NormalizedEmail = string.IsNullOrWhiteSpace(user.Email) ? null : Normalize(user.Email!);
        return await _users.AddAsync(user, ct);
    }

    public async Task UpdateAsync(User user, CancellationToken ct = default)
    {
        if (user.Id <= 0) throw new InvalidOperationException("User.Id must be set for update.");
        ValidateUser(user);
        user.NormalizedUsername = Normalize(user.Username);
        user.NormalizedEmail = string.IsNullOrWhiteSpace(user.Email) ? null : Normalize(user.Email!);
        await _users.UpdateAsync(user, ct);
    }

    public Task DeleteAsync(int id, CancellationToken ct = default)
        => _users.DeleteAsync(id, ct);

    public async Task TouchLastLoginAsync(int userId, CancellationToken ct = default)
    {
        var user = await _users.GetByIdAsync(userId, ct)
                   ?? throw new InvalidOperationException($"User {userId} not found.");
        user.LastLoginAtUtc = DateTime.UtcNow;
        await _users.UpdateAsync(user, ct);
    }

    private static void ValidateUser(User user)
    {
        if (string.IsNullOrWhiteSpace(user.Username))
            throw new ArgumentException("Username is required.", nameof(user.Username));
        if (user.Username.Length > 32)
            throw new ArgumentException("Username must be <= 32 characters.", nameof(user.Username));
        if (user.PasswordHash is null || user.PasswordHash.Length == 0)
            throw new ArgumentException("PasswordHash is required.", nameof(user.PasswordHash));
        if (user.PasswordSalt is null || user.PasswordSalt.Length == 0)
            throw new ArgumentException("PasswordSalt is required.", nameof(user.PasswordSalt));
        if (!string.IsNullOrWhiteSpace(user.PasswordAlgorithm) && user.PasswordAlgorithm.Length > 50)
            throw new ArgumentException("PasswordAlgorithm must be <= 50 characters.", nameof(user.PasswordAlgorithm));
    }

    private static string Normalize(string s) => s.Trim().ToUpperInvariant();
}