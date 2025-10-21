using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using CineShelf.Application.Services;
using CineShelf.Domain.Enums;
using CineShelf.Domain.Models;
using CineShelf.Application.Abstractions;

namespace CineShelf.Wpf.ViewModels;

public class MovieDetailsViewModel : INotifyPropertyChanged
{
    private readonly UserLibraryService _library;
    private readonly int _userId;
    private readonly IAuthService _auth;

    public Movie Movie { get; set; } 

    public event PropertyChangedEventHandler? PropertyChanged;

    private bool _isInWatchlist;
    public bool IsInWatchlist
    {
        get => _isInWatchlist;
        private set
        {
            _isInWatchlist = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(WatchlistButtonText));
        }
    }

    public string WatchlistButtonText => IsInWatchlist ? "Remove from Watchlist" : "Add to Watchlist";

    public ICommand ToggleWatchlistCommand { get; }
    public ICommand EditMovieCommand { get; }
    public ICommand DeleteMovieCommand { get; }

    public string Actors => Movie?.Actors ?? "(none)";
    public string Director => Movie?.Director ?? "(none)";

    public string GenresString
    {
        get
        {
            if (Movie?.MovieGenres != null && Movie.MovieGenres.Any())
            {
                var names = Movie.MovieGenres
                    .Select(mg => mg.Genre?.Name)
                    .Where(n => !string.IsNullOrWhiteSpace(n))
                    .Distinct()
                    .ToArray();

                if (names.Length > 0)
                    return string.Join(", ", names);
            }
            if (!string.IsNullOrWhiteSpace(Movie?.Genre))
                return Movie.Genre;
            if (!string.IsNullOrWhiteSpace(Movie?.PrimaryGenre?.Name))
                return Movie.PrimaryGenre.Name;
            return "(none)";
        }
    }

    public string RatingOutOf10
    {
        get
        {
            if (Movie?.PersonalRating.HasValue == true)
                return $"{Movie.PersonalRating.Value}/10";
            if (Movie?.RatingAverage.HasValue == true)
                return $"{Movie.RatingAverage.Value:F1}/10";
            return "N/A";
        }
    }

    public bool IsAdmin => _auth.CurrentUser?.Role == UserRole.Admin;

    public event EventHandler? EditMovieRequested;
    public event EventHandler? DeleteMovieRequested;

    public MovieDetailsViewModel(Movie movie, int userId, UserLibraryService library)
    {
        Movie = movie;
        _library = library;
        _userId = userId;

        _auth = CineShelf.Wpf.App.Services.GetService(typeof(IAuthService)) as IAuthService
            ?? throw new InvalidOperationException("Auth service not found");

        ToggleWatchlistCommand = new RelayCommand(async _ => await ToggleWatchlist());
        EditMovieCommand = new RelayCommand(_ => OnEditMovie());
        DeleteMovieCommand = new RelayCommand(async _ => await OnDeleteMovie());
        _ = LoadWatchlistStatusAsync();
    }

    private async Task LoadWatchlistStatusAsync()
    {
        var entries = await _library.GetForUserAsync(_userId, UserMovieStatus.Planned);
        IsInWatchlist = entries.Any(e => e.MovieId == Movie.Id);
    }

    private async Task ToggleWatchlist()
    {
        if (IsInWatchlist)
            await _library.RemoveAsync(_userId, Movie.Id);
        else
            await _library.SetStatusAsync(_userId, Movie, UserMovieStatus.Planned);

        await LoadWatchlistStatusAsync();
    }

    public void OnEditMovie()
    {
        EditMovieRequested?.Invoke(this, EventArgs.Empty);
    }

    public async Task OnDeleteMovie()
    {
        var result = MessageBox.Show("Are you sure you want to delete this movie?", "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (result != MessageBoxResult.Yes) return;

        var movieRepo = CineShelf.Wpf.App.Services.GetService(typeof(IMovieRepository)) as IMovieRepository;
        if (movieRepo != null)
        {
            await movieRepo.DeleteAsync(Movie.Id);
        }

        DeleteMovieRequested?.Invoke(this, EventArgs.Empty);
    }

    public void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}