using CineShelf.Domain.Enums;

namespace CineShelf.Domain.Models;

public sealed class UserMovie
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public int MovieId { get; set; }
    public Movie Movie { get; set; } = null!;

    public UserMovieStatus Status { get; set; }
    public int? Rating { get; set; }
    public string? Notes { get; set; }
    public string? Tags { get; set; }

    public DateTime CreatedAtUtc { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
}