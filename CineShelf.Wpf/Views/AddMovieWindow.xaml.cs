using System.Windows;
using CineShelf.Wpf.ViewModels;

namespace CineShelf.Wpf.Views
{
    public partial class AddMovieWindow : Window
    {
        public AddMovieWindow()
        {
            InitializeComponent();
            this.Loaded += AddMovieWindow_Loaded;
        }

        private void AddMovieWindow_Loaded(object sender, RoutedEventArgs e)
        {
            if (DataContext is AddMovieViewModel vm)
            {
                vm.SaveRequested += OnSaveRequested;
                vm.CancelRequested += OnCancelRequested;
            }
        }

        private void OnSaveRequested(object? sender, System.EventArgs e)
        {
            this.DialogResult = true;
            this.Close();
        }

        private void OnCancelRequested(object? sender, System.EventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }
    }
}