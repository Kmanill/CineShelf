using System;
using System.Threading.Tasks;
using System.Windows;
using CineShelf.Application.Abstractions;

namespace CineShelf.Wpf.Views.Auth
{
    public partial class SignUpWindow : Window
    {
        private readonly IAuthService _auth;

        public SignUpWindow(IAuthService auth)
        {
            InitializeComponent();
            _auth = auth;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private async void SignUp_Click(object sender, RoutedEventArgs e)
        {
            await SignUpAsync();
        }

        private async Task SignUpAsync()
        {
            ErrorText.Visibility = Visibility.Collapsed;
            try
            {
                var username = (UsernameBox.Text ?? string.Empty).Trim();
                var email = string.IsNullOrWhiteSpace(EmailBox.Text) ? null : EmailBox.Text.Trim();
                var password = PassBox.Password ?? string.Empty;

                await _auth.SignUpAsync(username, email, password);
                DialogResult = true;
            }
            catch (Exception ex)
            {
                ErrorText.Text = ex.Message;
                ErrorText.Visibility = Visibility.Visible;
            }
        }

        private void SignIn_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}