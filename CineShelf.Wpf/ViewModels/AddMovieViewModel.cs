using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Microsoft.Win32;
using CineShelf.Domain.Models;

namespace CineShelf.Wpf.ViewModels
{
    public class AddMovieViewModel : INotifyPropertyChanged, IDataErrorInfo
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

        public string PosterPath { get => _posterPath; set { _posterPath = value; OnPropertyChanged(); } }
        private string _posterPath;

        public ICommand SaveCommand { get; }
        public ICommand CancelCommand { get; }
        public ICommand ChoosePosterCommand { get; }

        public event PropertyChangedEventHandler? PropertyChanged;

        public event EventHandler? SaveRequested;
        public event EventHandler? CancelRequested;

        public AddMovieViewModel()
        {
            SaveCommand = new RelayCommand(_ => OnSave());
            CancelCommand = new RelayCommand(_ => OnCancel());
            ChoosePosterCommand = new RelayCommand(_ => ChoosePoster());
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

        private void ChoosePoster()
        {
            var dialog = new OpenFileDialog();
            dialog.Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp";
            if (dialog.ShowDialog() == true)
            {
                PosterPath = dialog.FileName;
            }
        }

        public Movie GetNewMovie()
        {
            var posterFinalPath = PosterPath;
            if (!string.IsNullOrWhiteSpace(PosterPath) && System.IO.File.Exists(PosterPath))
            {
                var postersDir = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Posters");
                if (!System.IO.Directory.Exists(postersDir))
                    System.IO.Directory.CreateDirectory(postersDir);
                var fileName = Guid.NewGuid().ToString() + System.IO.Path.GetExtension(PosterPath);
                var destPath = System.IO.Path.Combine(postersDir, fileName);
                System.IO.File.Copy(PosterPath, destPath, true);
                posterFinalPath = destPath;
            }

            return new Movie
            {
                Title = Title,
                Year = int.TryParse(Year, out var y) ? y : (int?)null,
                Genre = Genres,
                Director = Director,
                Actors = Actors,
                Description = Description,
                PersonalRating = int.TryParse(PersonalRating, out var r) ? r : (int?)null,
                PosterPath = posterFinalPath,
                DateAdded = DateTime.UtcNow
            };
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
                        if (!string.IsNullOrWhiteSpace(PersonalRating) && (!int.TryParse(PersonalRating, out var r) || r < 0 || r > 10))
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