using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using CineShelf.Application.Abstractions;
using CineShelf.Domain.Models;

namespace CineShelf.Application.Services;

public sealed class AuthService : IAuthService
{
    private readonly IUserRepository _users;
    private readonly IPasswordHasher _hasher;

    public User? CurrentUser { get; private set; }

    private static readonly string PersistFile =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CineShelf", "persisted_user.txt");

    public AuthService(IUserRepository users, IPasswordHasher hasher)
    {
        _users = users;
        _hasher = hasher;
        EnsurePersistFolder();
    }

    private static void EnsurePersistFolder()
    {
        var dir = Path.GetDirectoryName(PersistFile);
        if (!Directory.Exists(dir))
            Directory.CreateDirectory(dir!);
    }

    public async Task<User> SignUpAsync(string username, string? email, string password)
    {
        if (string.IsNullOrWhiteSpace(username)) throw new ArgumentException("Username is required.");
        if (string.IsNullOrWhiteSpace(password) || password.Length < 6) throw new ArgumentException("Password must be at least 6 characters.");

        var normUser = username.Trim().ToLowerInvariant();
        var normEmail = string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant();

        var exists = await _users.ExistsByUsernameOrEmailAsync(normUser, normEmail);
        if (exists) throw new InvalidOperationException("Username or email already exists.");

        var (hash, salt, algo) = _hasher.Hash(password);

        var user = new User
        {
            Username = username.Trim(),
            NormalizedUsername = normUser,
            Email = email,
            NormalizedEmail = normEmail,
            PasswordHash = hash,
            PasswordSalt = salt,
            PasswordAlgorithm = algo,
            CreatedAtUtc = DateTime.UtcNow
        };

        user = await _users.AddAsync(user);

        CurrentUser = user;
        await PersistLoginAsync(user);
        return user;
    }

    public async Task<User> SignInAsync(string usernameOrEmail, string password)
    {
        var key = usernameOrEmail.Trim().ToLowerInvariant();

        var user = await _users.GetByUsernameOrEmailAsync(key)
                  ?? throw new InvalidOperationException("Invalid credentials.");

        if (!_hasher.Verify(password, user.PasswordHash, user.PasswordSalt))
            throw new InvalidOperationException("Invalid credentials.");

        user.LastLoginAtUtc = DateTime.UtcNow;
        await _users.UpdateAsync(user);

        CurrentUser = user;
        await PersistLoginAsync(user);
        return user;
    }

    public Task SignOutAsync()
    {
        CurrentUser = null;
        ClearPersistedLogin();
        return Task.CompletedTask;
    }

    private async Task PersistLoginAsync(User user)
    {
        try
        {
            EnsurePersistFolder();
            await File.WriteAllTextAsync(PersistFile, user.Id.ToString());
        }
        catch { /* ignore errors for now */ }
    }

    private void ClearPersistedLogin()
    {
        try
        {
            if (File.Exists(PersistFile))
                File.Delete(PersistFile);
        }
        catch { /* ignore errors for now */ }
    }

    public async Task<User?> TryAutoLoginAsync()
    {
        try
        {
            System.Diagnostics.Debug.WriteLine("Trying autologin...");
            if (!File.Exists(PersistFile))
            {
                System.Diagnostics.Debug.WriteLine("Persist file not found.");
                return null;
            }
            var idStr = await File.ReadAllTextAsync(PersistFile);
            System.Diagnostics.Debug.WriteLine($"Persisted user id: {idStr}");
            if (int.TryParse(idStr.Trim(), out var id))
            {
                var user = await _users.GetByIdAsync(id);
                if (user != null)
                {
                    CurrentUser = user;
                    System.Diagnostics.Debug.WriteLine($"Autologin succeeded for user {user.Username}");
                    return user;
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine("No user found for persisted id.");
                }
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("Persisted id is not a valid integer.");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Autologin error: {ex}");
        }
        return null;
    }
}