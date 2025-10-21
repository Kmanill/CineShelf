using System.Windows;
using CineShelf.Wpf.ViewModels;

namespace CineShelf.Wpf.Views
{
    public partial class EditMovieWindow : Window
    {
        public EditMovieWindow()
        {
            InitializeComponent();

            this.Loaded += EditMovieWindow_Loaded;
        }

        private void EditMovieWindow_Loaded(object sender, RoutedEventArgs e)
        {
            if (DataContext is EditMovieViewModel vm)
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