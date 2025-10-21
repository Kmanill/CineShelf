using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using CineShelf.Domain.Models;

namespace CineShelf.Wpf.ViewModels
{
    public class EditMovieViewModel : INotifyPropertyChanged, IDataErrorInfo
    {
        public string Title { get => _title; set { _title = value; OnPropertyChanged(); } }
        private string _title;

        public string Year { get => _year; set { _year = value; OnPropertyChanged(); } }
        private string _year;

        public string Genres { get => _genres; set { _genres = value; OnPropertyChanged(); } }
        private string _genres;

        public string Director { get => _director; set { _director = value; OnPropertyChanged(); } }
        private string _director;

        public string Actors { get => _actors; set { _actors = value; OnPropertyChanged(); } }
        private string _actors;

        public string Description { get => _description; set { _description = value; OnPropertyChanged(); } }
        private string _description;

        public string PersonalRating { get => _personalRating; set { _personalRating = value; OnPropertyChanged(); } }
        private string _personalRating;

        public ObservableCollection<Genre> AllGenres { get; }

        public ICommand SaveCommand { get; }
        public ICommand CancelCommand { get; }

        public event PropertyChangedEventHandler? PropertyChanged;

        public event EventHandler? SaveRequested;
        public event EventHandler? CancelRequested;

        public EditMovieViewModel(Movie movie, ObservableCollection<Genre> allGenres)
        {
            _title = movie.Title;
            _year = movie.Year?.ToString() ?? "";
            _genres = movie.MovieGenres != null && movie.MovieGenres.Any()
                ? string.Join(", ", movie.MovieGenres.Select(mg => mg.Genre?.Name).Where(n => !string.IsNullOrWhiteSpace(n)))
                : movie.Genre ?? "";
            _director = movie.Director ?? string.Empty;
            _actors = movie.Actors ?? string.Empty;
            _description = movie.Description ?? string.Empty;
            _personalRating = movie.PersonalRating?.ToString() ?? "";

            AllGenres = allGenres;

            SaveCommand = new RelayCommand(_ => OnSave());
            CancelCommand = new RelayCommand(_ => OnCancel());
        }

        private void OnSave()
        {
            if (HasErrors) return;
            SaveRequested?.Invoke(this, EventArgs.Empty);
        }

        private void OnCancel()
        {
            CancelRequested?.Invoke(this, EventArgs.Empty);
        }

        public void ApplyChangesTo(Movie movie)
        {
            movie.Title = Title;
            movie.Year = int.TryParse(Year, out int y) ? y : (int?)null;
            movie.Genre = Genres;
            movie.Director = Director;
            movie.Actors = Actors;
            movie.Description = Description;
            movie.PersonalRating = int.TryParse(PersonalRating, out int rating) ? rating : (int?)null;

            if (movie.MovieGenres != null)
                movie.MovieGenres.Clear();

            var genreNames = Genres.Split(',')
                .Select(g => g.Trim())
                .Where(g => !string.IsNullOrEmpty(g))
                .Distinct();

            foreach (var genreName in genreNames)
            {
                movie.MovieGenres ??= new List<MovieGenre>();
                var existingGenre = AllGenres.FirstOrDefault(g => g.Name.Equals(genreName, System.StringComparison.OrdinalIgnoreCase));
                movie.MovieGenres.Add(new MovieGenre
                {
                    Genre = existingGenre ?? new Genre { Name = genreName }
                });
            }
        }

        public string Error => null;
        public string this[string columnName]
        {
            get
            {
                switch (columnName)
                {
                    case nameof(Title):
                        if (string.IsNullOrWhiteSpace(Title))
                            return "Title is required.";
                        break;
                    case nameof(Year):
                        if (!int.TryParse(Year, out var y) || y < 1880 || y > 2100)
                            return "Year must be between 1880 and 2100.";
                        break;
                    case nameof(PersonalRating):
                        if (!int.TryParse(PersonalRating, out var r) || r < 0 || r > 10)
                            return "Personal rating must be from 0 to 10.";
                        break;
                }
                return string.Empty;
            }
        }

        public bool HasErrors =>
            !string.IsNullOrEmpty(this[nameof(Title)]) ||
            !string.IsNullOrEmpty(this[nameof(Year)]) ||
            !string.IsNullOrEmpty(this[nameof(PersonalRating)]);

        protected void OnPropertyChanged([CallerMemberName] string? name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}