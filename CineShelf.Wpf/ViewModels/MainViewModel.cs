using CineShelf.Application.Abstractions;
using CineShelf.Application.Services;
using CineShelf.Domain.Enums;
using CineShelf.Domain.Models;
using CineShelf.Wpf.Views;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;

namespace CineShelf.Wpf.ViewModels
{
    public sealed class MainViewModel : INotifyPropertyChanged
    {
        private readonly IExternalMovieCatalog _catalog;
        private readonly IMovieRepository _movieRepo;
        private readonly IGenreRepository _genreRepo;
        private readonly IAuthService _auth;
        private readonly UserLibraryService _library;
        private CancellationTokenSource? _cts;
        private const int SearchDebounceMs = 350;

        public ObservableCollection<Movie> Movies { get; } = new();
        public ObservableCollection<string> Genres { get; } = new();
        public ObservableCollection<Movie> Watchlist { get; } = new();

        private Dictionary<string, int> _genreNameToId = new(StringComparer.CurrentCultureIgnoreCase);

        public int CurrentUserId => _auth.CurrentUser?.Id ?? 0;
        public UserLibraryService UserLibraryService => _library;

        private string? _searchText;
        public string? SearchText
        {
            get => _searchText;
            set
            {
                if (_searchText == value) return;
                _searchText = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsSearching));
                _ = RefreshAsync();
            }
        }

        public bool IsSearching => !string.IsNullOrWhiteSpace(SearchText);

        private string? _selectedGenre;
        public string? SelectedGenre
        {
            get => _selectedGenre;
            set { if (_selectedGenre == value) return; _selectedGenre = value; OnPropertyChanged(); _ = RefreshAsync(); }
        }

        private bool _isCategoriesExpanded;
        public bool IsCategoriesExpanded
        {
            get => _isCategoriesExpanded;
            set { if (value == _isCategoriesExpanded) return; _isCategoriesExpanded = value; OnPropertyChanged(); }
        }

        public string FilterSummary => $"Total: {Movies.Count}";

        public Movie[] Top10Rated => Movies
            .Where(m => (m.PersonalRating.HasValue && m.PersonalRating > 0) || (m.RatingAverage.HasValue && m.RatingAverage > 0))
            .OrderByDescending(m => m.PersonalRating ?? (int)(m.RatingAverage ?? 0))
            .ThenBy(m => m.Title)
            .Take(10)
            .ToArray();

        public Movie[] RecentlyAdded => Movies
            .OrderByDescending(m => m.DateAdded)
            .Take(12)
            .ToArray();

        public Movie[] FilteredMovies => Movies.ToArray();

        private bool _showingWatchlist;
        public bool ShowingWatchlist
        {
            get => _showingWatchlist;
            set
            {
                if (_showingWatchlist == value) return;
                _showingWatchlist = value;
                OnPropertyChanged();
            }
        }

        public bool ShowingHome => !_showingWatchlist;

        private Movie? _selectedMovie;
        public Movie? SelectedMovie
        {
            get => _selectedMovie;
            set
            {
                if (_selectedMovie == value) return;
                _selectedMovie = value;
                OnPropertyChanged();
            }
        }

        public ICommand AddMovieCommand { get; }
        public ICommand FilterByGenreCommand { get; }
        public ICommand ClearFiltersCommand { get; }
        public ICommand ShowTopRatedCommand { get; }
        public ICommand FilterThisYearCommand { get; }
        public ICommand HomeCommand { get; }
        public ICommand ShowWatchlistCommand { get; }
        public ICommand AddToWatchlistCommand { get; }
        public ICommand RemoveFromWatchlistCommand { get; }
        public ICommand ShowMovieDetailsCommand { get; }
        public ICommand ImportMoviesCommand { get; }
        public ICommand RefreshCommand { get; }

        public bool IsAdmin => _auth.CurrentUser?.Role == UserRole.Admin;

        public MainViewModel(
            IExternalMovieCatalog catalog,
            IMovieRepository movieRepo,
            IGenreRepository genreRepo,
            IAuthService auth,
            UserLibraryService library)
        {
            _catalog = catalog;
            _movieRepo = movieRepo;
            _genreRepo = genreRepo;
            _auth = auth;
            _library = library;

            AddMovieCommand = new RelayCommand(_ =>
            {
                if (!IsAdmin) return;
                var addVm = new AddMovieViewModel();
                var addWin = new AddMovieWindow { DataContext = addVm, Owner = System.Windows.Application.Current.MainWindow };
                if (addWin.ShowDialog() == true)
                {
                    var newMovie = addVm.GetNewMovie();
                    var movieRepo = CineShelf.Wpf.App.Services.GetService(typeof(IMovieRepository)) as IMovieRepository;
                    if (movieRepo != null)
                    {
                        Task.Run(async () =>
                        {
                            await movieRepo.AddAsync(newMovie);
                            await System.Windows.Application.Current.Dispatcher.InvokeAsync(() => LoadInitialAsync());
                        });
                    }
                }
            });
            HomeCommand = new RelayCommand(_ => {
                ShowingWatchlist = false;
                SelectedGenre = null;
                SearchText = "";
                _ = RefreshAsync();
            });
            ShowWatchlistCommand = new RelayCommand(_ => {
                ShowingWatchlist = true;
                _ = LoadWatchlistAsync();
            });
            FilterByGenreCommand = new RelayCommand(g => {
                ShowingWatchlist = false;
                SelectedGenre = g as string;
            });
            ClearFiltersCommand = new RelayCommand(_ => {
                SearchText = "";
                SelectedGenre = null;
                ShowingWatchlist = false;
            });
            ShowTopRatedCommand = new RelayCommand(_ => {
                ShowingWatchlist = false;
                _ = RefreshAsync(forceTopRated: true);
            });
            FilterThisYearCommand = new RelayCommand(_ => {
                ShowingWatchlist = false;
                _ = RefreshAsync(year: DateTime.Now.Year);
            });

            AddToWatchlistCommand = new RelayCommand(async m =>
            {
                if (m is Movie movie && _auth.CurrentUser != null)
                {
                    await _library.SetStatusAsync(_auth.CurrentUser.Id, movie, UserMovieStatus.Planned);
                    await LoadWatchlistAsync();
                }
            });

            RemoveFromWatchlistCommand = new RelayCommand(async m =>
            {
                if (m is Movie movie && _auth.CurrentUser != null)
                {
                    await _library.RemoveAsync(_auth.CurrentUser.Id, movie.Id);
                    await LoadWatchlistAsync();
                }
            });

            ShowMovieDetailsCommand = new RelayCommand(m =>
            {
                if (m is Movie movie && _auth.CurrentUser != null)
                {
                    var detailsVm = new MovieDetailsViewModel(movie, _auth.CurrentUser.Id, _library);
                    var wnd = new MovieDetailsWindow { DataContext = detailsVm, Owner = System.Windows.Application.Current.MainWindow };
                    wnd.ShowDialog();
                }
            });

            ImportMoviesCommand = new RelayCommand(async _ =>
            {
                if (!IsAdmin) return;
                await ImportAndRefreshMoviesAsync();
            });

            RefreshCommand = new RelayCommand(async _ => await LoadInitialAsync());
        }

        public async Task LoadInitialAsync()
        {
            var genres = await _genreRepo.GetAllAsync();
            _genreNameToId = genres.ToDictionary(g => g.Name, g => g.Id, StringComparer.CurrentCultureIgnoreCase);
            Genres.Clear();
            foreach (var g in genres.Select(g => g.Name).OrderBy(x => x)) Genres.Add(g);

            await RefreshAsync();
            await LoadWatchlistAsync();

            OnPropertyChanged(nameof(FilteredMovies));
            OnPropertyChanged(nameof(Top10Rated));
            OnPropertyChanged(nameof(RecentlyAdded));
            OnPropertyChanged(nameof(FilterSummary));
        }

        private async Task RefreshAsync(bool forceTopRated = false, int? year = null)
        {
            _cts?.Cancel();
            _cts = new CancellationTokenSource();
            var ct = _cts.Token;

            try
            {
                if (ShowingWatchlist)
                {
                    return;
                }

                if (!forceTopRated && string.IsNullOrWhiteSpace(SelectedGenre) && !string.IsNullOrWhiteSpace(SearchText))
                    await Task.Delay(SearchDebounceMs, ct);

                IReadOnlyList<Movie> list = await _movieRepo.GetAllAsync(ct);

                if (forceTopRated)
                {
                    list = list.OrderByDescending(m => m.PersonalRating ?? (int)(m.RatingAverage ?? 0)).Take(10).ToList();
                }
                else
                {
                    if (!string.IsNullOrWhiteSpace(SearchText) && SearchText!.Trim().Length >= 2)
                        list = list.Where(m => m.Title != null && m.Title.Contains(SearchText.Trim(), StringComparison.CurrentCultureIgnoreCase)).ToList();

                    int? genreId = null;
                    if (!string.IsNullOrWhiteSpace(SelectedGenre) && _genreNameToId.TryGetValue(SelectedGenre!, out var gid))
                        genreId = gid;

                    if (genreId.HasValue)
                        list = list.Where(m =>
                            (m.MovieGenres?.Any(g => g.GenreId == genreId.Value) == true) ||
                            m.Genre == SelectedGenre ||
                            (m.PrimaryGenre?.Id == genreId.Value)
                        ).ToList();

                    if (year.HasValue)
                        list = list.Where(m => m.Year == year.Value).ToList();
                }

                Movies.Clear();
                foreach (var m in list) Movies.Add(m);

                OnPropertyChanged(nameof(FilteredMovies));
                OnPropertyChanged(nameof(Top10Rated));
                OnPropertyChanged(nameof(RecentlyAdded));
                OnPropertyChanged(nameof(FilterSummary));
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"External catalog error: {ex}");
            }
        }

        public async Task LoadWatchlistAsync()
        {
            if (_auth.CurrentUser == null) return;
            var entries = await _library.GetForUserAsync(_auth.CurrentUser.Id, UserMovieStatus.Planned);
            Watchlist.Clear();
            foreach (var entry in entries)
            {
                if (entry.Movie != null)
                    Watchlist.Add(entry.Movie);
            }
            OnPropertyChanged(nameof(Watchlist));
        }

        public async Task ImportAndRefreshMoviesAsync()
        {
            var tmdbMovies = await _catalog.GetPopularAsync();
            foreach (var movie in tmdbMovies)
            {
                var existing = await _movieRepo.GetByIdAsync(movie.Id);
                if (existing == null)
                {
                    await _movieRepo.AddAsync(movie);
                }
            }
            await LoadInitialAsync();
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string? name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public sealed class RelayCommand : ICommand
    {
        private readonly Action<object?> _exec;
        private readonly Func<object?, bool>? _can;
        public RelayCommand(Action<object?> execute, Func<object?, bool>? canExecute = null)
        { _exec = execute; _can = canExecute; }
        public bool CanExecute(object? parameter) => _can?.Invoke(parameter) ?? true;
        public void Execute(object? parameter) => _exec(parameter);
        public event EventHandler? CanExecuteChanged { add { } remove { } }
    }
}