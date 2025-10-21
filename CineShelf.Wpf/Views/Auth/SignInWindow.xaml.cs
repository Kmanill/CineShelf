using System;
using System.Threading.Tasks;
using System.Windows;
using CineShelf.Application.Abstractions;

namespace CineShelf.Wpf.Views.Auth
{
    public partial class SignInWindow : Window
    {
        private readonly IAuthService _auth;

        public SignInWindow(IAuthService auth)
        {
            InitializeComponent();
            _auth = auth;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private async void SignIn_Click(object sender, RoutedEventArgs e)
        {
            await SignInAsync();
        }

        private async Task SignInAsync()
        {
            ErrorText.Visibility = Visibility.Collapsed;
            try
            {
                var userKey = (UserBox.Text ?? string.Empty).Trim();
                var password = PassBox.Password ?? string.Empty;

                await _auth.SignInAsync(userKey, password);
                DialogResult = true;
            }
            catch (Exception ex)
            {
                ErrorText.Text = ex.Message;
                ErrorText.Visibility = Visibility.Visible;
            }
        }

        private void SignUp_Click(object sender, RoutedEventArgs e)
        {
            var win = new SignUpWindow(_auth) { Owner = this };
            var result = win.ShowDialog();
            if (result == true)
            {
                if (_auth.CurrentUser != null)
                {
                    UserBox.Text = _auth.CurrentUser.Username;
                    PassBox.Password = ""; 
                }
            }
        }
    }
}