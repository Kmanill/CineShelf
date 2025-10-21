namespace CineShelf.Application.Abstractions;

public sealed class MovieQuery
{
    public string? TitleContains { get; set; }
    public string? Genre { get; set; }
    public int? Year { get; set; }
    public int? MinPersonalRating { get; set; }
    public int? MaxPersonalRating { get; set; }
}