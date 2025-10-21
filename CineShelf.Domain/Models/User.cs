using CineShelf.Domain.Enums;

namespace CineShelf.Domain.Models;

public sealed class User
{
    public int Id { get; set; }

    public string Username { get; set; } = "";
    public string NormalizedUsername { get; set; } = "";

    public string? Email { get; set; }
    public string? NormalizedEmail { get; set; }

    public byte[] PasswordHash { get; set; } = [];
    public byte[] PasswordSalt { get; set; } = [];
    public string? PasswordAlgorithm { get; set; }

    public DateTime? PasswordChangedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? LastLoginAtUtc { get; set; }

    public UserRole Role { get; set; } = UserRole.Standard;
}