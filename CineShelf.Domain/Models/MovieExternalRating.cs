using CineShelf.Domain.Enums;

namespace CineShelf.Domain.Models;

public sealed class MovieExternalRating
{
    public int MovieId { get; set; }
    public Movie Movie { get; set; } = null!;

    public RatingSource Source { get; set; }

    public double? Value { get; set; }
    public int? Votes { get; set; }
    public DateTime? RefreshedAtUtc { get; set; }
}