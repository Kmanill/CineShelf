using CineShelf.Application.Abstractions;
using CineShelf.Domain.Models;
using CineShelf.Wpf.ViewModels;
using CineShelf.Wpf.Views.Auth;
using Microsoft.Extensions.DependencyInjection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace CineShelf.Wpf
{
    public partial class MainWindow : Window
    {
        private readonly MainViewModel _vm;

        public MainWindow()
        {
            InitializeComponent();
            _vm = App.Services.GetRequiredService<MainViewModel>();
            DataContext = _vm;
        }

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            await _vm.LoadInitialAsync();
        }

        private void SignIn_Click(object sender, RoutedEventArgs e)
        {
            var auth = App.Services.GetRequiredService<IAuthService>();
            var win = new SignInWindow(auth) { Owner = this };
            var result = win.ShowDialog();
            if (result == true)
            {
                _ = _vm.LoadInitialAsync();
            }
        }

        private void SignUp_Click(object sender, RoutedEventArgs e)
        {
            var auth = App.Services.GetRequiredService<IAuthService>();
            var win = new SignUpWindow(auth) { Owner = this };
            var result = win.ShowDialog();
            if (result == true)
            {
                _ = _vm.LoadInitialAsync();
            }
        }

        private async void SignOut_Click(object sender, RoutedEventArgs e)
        {
            var auth = App.Services.GetRequiredService<IAuthService>();
            await auth.SignOutAsync();
            await _vm.LoadInitialAsync();

            var win = new SignInWindow(auth) { Owner = this };
            var result = win.ShowDialog();
            if (result != true)
            {
                Close();
            }
        }

        private void MovieListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (DataContext is MainViewModel vm && ((ListBox)sender).SelectedItem is Movie movie)
            {
                var detailsVm = new MovieDetailsViewModel(movie, vm.CurrentUserId, vm.UserLibraryService);
                var detailsWin = new CineShelf.Wpf.Views.MovieDetailsWindow(detailsVm) { Owner = this };

                detailsVm.EditMovieRequested += async (s, args) =>
                {
                    await vm.LoadInitialAsync();
                };
                detailsVm.DeleteMovieRequested += async (s, args) =>
                {
                    await vm.LoadInitialAsync();
                };

                detailsWin.ShowDialog();
            }
        }
    }
}