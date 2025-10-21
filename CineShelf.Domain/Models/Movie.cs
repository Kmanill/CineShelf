using System.Collections.Generic;

namespace CineShelf.Domain.Models;

public sealed class Movie
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public int? Year { get; set; }
    public string? Director { get; set; }
    public string? Actors { get; set; }
    public string? Description { get; set; }
    public string? PosterPath { get; set; }
    public double? RatingAverage { get; set; }
    public int? RatingCount { get; set; }
    public string? ExternalId { get; set; }
    public int? PrimaryGenreId { get; set; }
    public Genre? PrimaryGenre { get; set; }
    public DateTime DateAdded { get; set; }
    public ICollection<MovieGenre> MovieGenres { get; set; } = new List<MovieGenre>();
    public ICollection<MovieExternalRating> ExternalRatings { get; set; } = new List<MovieExternalRating>();
    public string? Genre { get; set; }
    public int? PersonalRating { get; set; }

    public string GenresString
    {
        get
        {
            if (MovieGenres != null && MovieGenres.Count > 0)
                return string.Join(", ", MovieGenres.Select(mg => mg.Genre?.Name).Where(name => !string.IsNullOrWhiteSpace(name)));
            if (!string.IsNullOrWhiteSpace(Genre))
                return Genre;
            return "";
        }
    }
}
