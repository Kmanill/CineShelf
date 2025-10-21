using CineShelf.Application.Abstractions;
using CineShelf.Application.Services;
using CineShelf.Domain.Models;
using CineShelf.Infrastructure.Extensions;
using CineShelf.Wpf.ViewModels;
using CineShelf.Wpf.Views.Auth;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Net;
using System.Windows;

namespace CineShelf.Wpf;

public partial class App : System.Windows.Application
{
    public static ServiceProvider Services { get; private set; } = null!;

    protected override async void OnStartup(StartupEventArgs e)
    {
#pragma warning disable SYSLIB0039
        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12 | (SecurityProtocolType)12288;
#pragma warning restore SYSLIB0039

        var sc = new ServiceCollection();

        sc.AddCineShelfInfrastructure();

        var apiKey = Environment.GetEnvironmentVariable("CINESHELF_TMDB_KEY")
                     ?? "9489672a5cc941af123796a05d6d3615";
        sc.AddTmdbCatalog(apiKey);

        sc.AddSingleton<IAuthService, AuthService>();
        sc.AddSingleton<UserLibraryService>();
        sc.AddSingleton<MainViewModel>();

        Services = sc.BuildServiceProvider();

        base.OnStartup(e);

        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        var auth = Services.GetRequiredService<IAuthService>();
        bool authenticated = false;

        User? autoUser = null;
        try
        {
            autoUser = await auth.TryAutoLoginAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine("Autologin error: " + ex);
        }

        if (autoUser != null && auth.CurrentUser != null)
        {
            authenticated = true;
        }
        else
        {
            while (true)
            {
                var signInWindow = new SignInWindow(auth);
                MainWindow = signInWindow;
                bool? result = signInWindow.ShowDialog();

                if (result == true && auth.CurrentUser != null)
                {
                    authenticated = true;
                    break;
                }
                else if (result == false)
                {
                    Shutdown();
                    return;
                }
            }
        }

        if (authenticated)
        {
            var mainWindow = new MainWindow();
            MainWindow = mainWindow;
            mainWindow.Show();
        }
        else
        {
            Shutdown();
        }
    }
}