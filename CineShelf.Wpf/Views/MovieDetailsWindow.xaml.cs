using System.Windows;
using CineShelf.Wpf.ViewModels;
using CineShelf.Wpf.Views;
using System.Collections.ObjectModel;
using CineShelf.Application.Abstractions;
using System.Threading.Tasks;
using CineShelf.Domain.Models;
using System.Linq;

namespace CineShelf.Wpf.Views
{
    public partial class MovieDetailsWindow : Window
    {
        public MovieDetailsWindow()
        {
            InitializeComponent();
            this.Loaded += MovieDetailsWindow_Loaded;
        }

        public MovieDetailsWindow(object viewModel) : this()
        {
            DataContext = viewModel;
        }

        private void MovieDetailsWindow_Loaded(object sender, RoutedEventArgs e)
        {
            if (DataContext is MovieDetailsViewModel vm)
            {
                vm.EditMovieRequested += Vm_EditMovieRequested;
            }
        }

        private async void Vm_EditMovieRequested(object? sender, EventArgs e)
        {
            if (DataContext is MovieDetailsViewModel vm)
            {
                var genreRepo = CineShelf.Wpf.App.Services.GetService(typeof(IGenreRepository)) as IGenreRepository;
                ObservableCollection<Genre> allGenres;
                if (genreRepo != null)
                {
                    var genres = await genreRepo.GetAllAsync();
                    allGenres = new ObservableCollection<Genre>(genres);
                }
                else
                {
                    allGenres = new ObservableCollection<Genre>
                    {
                        new Genre { Name = "Action" }, new Genre { Name = "Comedy" },
                        new Genre { Name = "Drama" }, new Genre { Name = "Fantasy" }
                    };
                }

                var editVm = new EditMovieViewModel(vm.Movie, allGenres);
                var editWin = new EditMovieWindow { DataContext = editVm, Owner = this };

                if (editWin.ShowDialog() == true)
                {
                    editVm.ApplyChangesTo(vm.Movie);

                    var movieRepo = CineShelf.Wpf.App.Services.GetService(typeof(IMovieRepository)) as IMovieRepository;
                    if (movieRepo != null)
                    {
                        await movieRepo.UpdateAsync(vm.Movie);
                    }

                    if (movieRepo != null)
                    {
                        var updatedMovie = await movieRepo.GetByIdAsync(vm.Movie.Id);
                        if (updatedMovie != null)
                        {
                            vm.Movie.Title = updatedMovie.Title;
                            vm.Movie.Year = updatedMovie.Year;
                            vm.Movie.Genre = updatedMovie.Genre;
                            vm.Movie.Director = updatedMovie.Director;
                            vm.Movie.Actors = updatedMovie.Actors;
                            vm.Movie.Description = updatedMovie.Description;
                            vm.Movie.PersonalRating = updatedMovie.PersonalRating;
                            vm.Movie.MovieGenres = updatedMovie.MovieGenres;
                            vm.Movie.PrimaryGenre = updatedMovie.PrimaryGenre;
                        }
                    }

                    vm.OnPropertyChanged(nameof(vm.Movie));
                    vm.OnPropertyChanged(nameof(vm.GenresString));
                    vm.OnPropertyChanged(nameof(vm.Actors));
                    vm.OnPropertyChanged(nameof(vm.Director));
                    vm.OnPropertyChanged(nameof(vm.RatingOutOf10));
                }
            }
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}