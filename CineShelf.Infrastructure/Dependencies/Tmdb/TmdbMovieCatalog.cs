using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using CineShelf.Application.Abstractions;
using CineShelf.Domain.Models;
using CineShelf.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CineShelf.Infrastructure.Dependencies.Tmdb
{
    public sealed class TmdbMovieCatalog : IExternalMovieCatalog, IDisposable
    {
        private readonly HttpClient _http;
        private readonly string _apiKey;
        private readonly JsonSerializerOptions _json = new() { PropertyNameCaseInsensitive = true };

        private Dictionary<int, string>? _genreMap;
        private readonly AppDbContext _db;

        public TmdbMovieCatalog(string apiKey, AppDbContext db)
        {
            if (string.IsNullOrWhiteSpace(apiKey))
                throw new ArgumentException("TMDB API key is missing. Provide it via env var CINESHELF_TMDB_KEY or DI.", nameof(apiKey));

            _apiKey = apiKey;
            _http = new HttpClient { BaseAddress = new Uri(TmdbOptions.ApiBase) };
            _db = db ?? throw new ArgumentNullException(nameof(db));
        }

        public void Dispose() => _http.Dispose();

        public async Task<IReadOnlyList<Movie>> GetPopularAsync(CancellationToken ct = default)
        {
            await EnsureGenreMapAsync(ct);
            var items = await GetManyPagesAsync("movie/popular?language=en-US", TmdbConstants.MaxPages, ct);
            var movies = await MapWithActorsGenresAndRatingsAsync(items, ct);
            return movies;
        }

        public async Task<IReadOnlyList<Movie>> GetTopRatedAsync(CancellationToken ct = default)
        {
            await EnsureGenreMapAsync(ct);
            var items = await GetManyPagesAsync("movie/top_rated?language=en-US", TmdbConstants.MaxPages, ct);
            var movies = await MapWithActorsGenresAndRatingsAsync(items, ct);
            return movies;
        }

        public async Task<IReadOnlyList<Movie>> SearchMoviesAsync(string query, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(query)) return Array.Empty<Movie>();
            await EnsureGenreMapAsync(ct);

            var url = $"search/movie?query={Uri.EscapeDataString(query)}&include_adult=false&language=en-US&page=1";
            var dto = await GetAsync<TmdbPagedResult<TmdbMovie>>(url, ct);
            var movies = await MapWithActorsGenresAndRatingsAsync(dto?.Results ?? [], ct);
            return movies;
        }

        public async Task<IReadOnlyList<Movie>> DiscoverAsync(int? genreId = null, int? year = null, CancellationToken ct = default)
        {
            await EnsureGenreMapAsync(ct);

            var baseUrl = "discover/movie?include_adult=false&include_video=false&language=en-US&sort_by=popularity.desc";
            if (genreId is { } gid) baseUrl += $"&with_genres={gid}";
            if (year is { } y) baseUrl += $"&primary_release_year={y}";

            var items = await GetManyPagesAsync(baseUrl, TmdbConstants.MaxPages, ct);
            var movies = await MapWithActorsGenresAndRatingsAsync(items, ct);
            return movies;
        }

        public async Task<IReadOnlyDictionary<int, string>> GetGenresAsync(CancellationToken ct = default)
        {
            var dto = await GetAsync<TmdbGenreList>("genre/movie/list?language=en-US", ct);
            return (dto?.Genres ?? []).ToDictionary(g => g.Id, g => g.Name ?? string.Empty);
        }

        private async Task EnsureGenreMapAsync(CancellationToken ct)
        {
            if (_genreMap != null) return;
            var genres = await GetGenresAsync(ct);

            foreach (var kvp in genres)
            {
                var dbGenre = await _db.Genres.FirstOrDefaultAsync(g => g.Id == kvp.Key, ct);
                if (dbGenre == null)
                {
                    dbGenre = new Genre { Id = kvp.Key, Name = kvp.Value };
                    _db.Genres.Add(dbGenre);
                    await _db.SaveChangesAsync(ct);
                }
            }

            _genreMap = new Dictionary<int, string>(genres);
        }

        private async Task<List<TmdbMovie>> GetManyPagesAsync(string baseRelativeUrl, int maxPages, CancellationToken ct)
        {
            var all = new List<TmdbMovie>(maxPages * TmdbConstants.PageSize);
            for (int page = 1; page <= maxPages; page++)
            {
                var sep = baseRelativeUrl.Contains('?') ? '&' : '?';
                var url = $"{baseRelativeUrl}{sep}page={page}";
                var dto = await GetAsync<TmdbPagedResult<TmdbMovie>>(url, ct);
                if (dto?.Results is { Count: > 0 })
                {
                    all.AddRange(dto.Results);

                    var totalPages = dto.TotalPages <= 0 ? maxPages : Math.Min(dto.TotalPages, maxPages);
                    if (page >= totalPages) break;

                    if (all.Count >= TmdbConstants.MaxItems) break;
                }
                else
                {
                    break;
                }
            }

            var seen = new HashSet<int>();
            var distinct = new List<TmdbMovie>(all.Count);
            foreach (var m in all)
            {
                if (seen.Add(m.Id))
                {
                    distinct.Add(m);
                    if (distinct.Count >= TmdbConstants.MaxItems) break;
                }
            }

            return distinct;
        }

        private async Task<List<Movie>> MapWithActorsGenresAndRatingsAsync(IEnumerable<TmdbMovie> src, CancellationToken ct)
        {
            var genreLookup = await _db.Genres.ToDictionaryAsync(g => g.Id, g => g, ct);

            var list = new List<Movie>();
            foreach (var m in src)
            {
                var genres = new List<MovieGenre>();
                if (m.GenreIds != null)
                {
                    foreach (var id in m.GenreIds)
                    {
                        Genre trackedGenre;
                        if (genreLookup.TryGetValue(id, out trackedGenre))
                        {
                            genres.Add(new MovieGenre
                            {
                                GenreId = id,
                                Genre = trackedGenre
                            });
                        }
                        else
                        {
                            var newGenre = new Genre { Id = id, Name = _genreMap != null && _genreMap.TryGetValue(id, out var name) ? name : "" };
                            _db.Genres.Add(newGenre);
                            await _db.SaveChangesAsync(ct);
                            genreLookup[id] = newGenre;
                            genres.Add(new MovieGenre
                            {
                                GenreId = id,
                                Genre = newGenre
                            });
                        }
                    }
                }

                var credits = await GetCreditsAsync(m.Id, ct);
                string actors = "";
                string director = "";

                if (credits != null)
                {
                    if (credits.Cast != null)
                        actors = string.Join(", ", credits.Cast.OrderBy(c => c.Order).Take(5).Select(c => c.Name).Where(n => !string.IsNullOrWhiteSpace(n)));

                    if (credits.Crew != null)
                        director = credits.Crew.FirstOrDefault(c => c.Job == "Director")?.Name ?? "";
                }

                var externalRatings = new List<MovieExternalRating>();
                if (m.VoteAverage.HasValue || m.VoteCount.HasValue)
                {
                    externalRatings.Add(new MovieExternalRating
                    {
                        MovieId = m.Id,
                        Source = RatingSource.Tmdb,
                        Value = m.VoteAverage,
                        Votes = m.VoteCount,
                        RefreshedAtUtc = DateTime.UtcNow
                    });
                }

                list.Add(new Movie
                {
                    Id = m.Id,
                    Title = m.Title ?? m.OriginalTitle ?? "",
                    Year = ParseYear(m.ReleaseDate),
                    Director = director,
                    PersonalRating = m.VoteAverage.HasValue ? (int)Math.Round(m.VoteAverage.Value) : null,
                    RatingAverage = m.VoteAverage,
                    RatingCount = m.VoteCount,
                    Description = m.Overview,
                    PosterPath = TmdbOptions.MakePosterUrl(m.PosterPath),
                    MovieGenres = genres,
                    Actors = actors,
                    PrimaryGenreId = genres.FirstOrDefault()?.GenreId,
                    PrimaryGenre = genres.FirstOrDefault()?.Genre,
                    ExternalRatings = externalRatings
                });
            }
            return list;
        }

        private async Task<TmdbCreditsExtended?> GetCreditsAsync(int movieId, CancellationToken ct)
        {
            try
            {
                var url = $"movie/{movieId}/credits?api_key={_apiKey}";
                return await _http.GetFromJsonAsync<TmdbCreditsExtended>(url, _json, ct);
            }
            catch
            {
                return null;
            }
        }

        private async Task<T?> GetAsync<T>(string relativeUrl, CancellationToken ct)
        {
            var sep = relativeUrl.Contains('?') ? '&' : '?';
            var url = $"{relativeUrl}{sep}api_key={_apiKey}";
            return await _http.GetFromJsonAsync<T>(url, _json, ct);
        }

        private static int? ParseYear(string? date)
        {
            if (string.IsNullOrWhiteSpace(date)) return null;
            if (DateTime.TryParse(date, out var d)) return d.Year;
            if (date.Length >= 4 && int.TryParse(date[..4], out var y)) return y;
            return null;
        }

        private sealed class TmdbPagedResult<TItem>
        {
            [JsonPropertyName("page")] public int Page { get; set; }
            [JsonPropertyName("results")] public List<TItem> Results { get; set; } = new();
            [JsonPropertyName("total_pages")] public int TotalPages { get; set; }
            [JsonPropertyName("total_results")] public int TotalResults { get; set; }
        }

        private sealed class TmdbMovie
        {
            [JsonPropertyName("id")] public int Id { get; set; }
            [JsonPropertyName("title")] public string? Title { get; set; }
            [JsonPropertyName("original_title")] public string? OriginalTitle { get; set; }
            [JsonPropertyName("overview")] public string? Overview { get; set; }
            [JsonPropertyName("poster_path")] public string? PosterPath { get; set; }
            [JsonPropertyName("backdrop_path")] public string? BackdropPath { get; set; }
            [JsonPropertyName("release_date")] public string? ReleaseDate { get; set; }
            [JsonPropertyName("vote_average")] public double? VoteAverage { get; set; }
            [JsonPropertyName("vote_count")] public int? VoteCount { get; set; }
            [JsonPropertyName("genre_ids")] public List<int>? GenreIds { get; set; }
        }

        private sealed class TmdbGenreList
        {
            [JsonPropertyName("genres")] public List<TmdbGenre> Genres { get; set; } = new();
        }

        private sealed class TmdbGenre
        {
            [JsonPropertyName("id")] public int Id { get; set; }
            [JsonPropertyName("name")] public string? Name { get; set; }
        }

        private sealed class TmdbCreditsExtended
        {
            [JsonPropertyName("cast")] public List<TmdbCastMember>? Cast { get; set; }
            [JsonPropertyName("crew")] public List<TmdbCrewMember>? Crew { get; set; }
        }
        private sealed class TmdbCastMember
        {
            [JsonPropertyName("cast_id")] public int CastId { get; set; }
            [JsonPropertyName("character")] public string? Character { get; set; }
            [JsonPropertyName("credit_id")] public string? CreditId { get; set; }
            [JsonPropertyName("gender")] public int? Gender { get; set; }
            [JsonPropertyName("id")] public int Id { get; set; }
            [JsonPropertyName("name")] public string? Name { get; set; }
            [JsonPropertyName("order")] public int Order { get; set; }
            [JsonPropertyName("profile_path")] public string? ProfilePath { get; set; }
        }
        private sealed class TmdbCrewMember
        {
            [JsonPropertyName("id")] public int Id { get; set; }
            [JsonPropertyName("name")] public string? Name { get; set; }
            [JsonPropertyName("job")] public string? Job { get; set; }
        }

        private static class TmdbConstants
        {
            public const int MaxItems = 1000;
            public const int PageSize = 20;
            public static readonly int MaxPages = (MaxItems + PageSize - 1) / PageSize;
        }
    }
}