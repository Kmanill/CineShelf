using System;

namespace CineShelf.Infrastructure.Dependencies.Tmdb;

public static class TmdbOptions
{
    public const string ApiBase = "https://api.themoviedb.org/3/";
    public const string ImageBase = "https://image.tmdb.org/t/p/";
    public const string PosterSize = "w500";

    public static string GetApiKey(string? explicitKey = null)
        => !string.IsNullOrWhiteSpace(explicitKey)
            ? explicitKey!
            : Environment.GetEnvironmentVariable("CINESHELF_TMDB_KEY") ?? "";

    public static string MakePosterUrl(string? posterPath)
    {
        if (string.IsNullOrWhiteSpace(posterPath)) return "";
        var p = posterPath.StartsWith("/") ? posterPath : "/" + posterPath;
        return $"{ImageBase}{PosterSize}{p}";
    }
}