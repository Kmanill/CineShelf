using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net.Http;
using System.Windows.Controls;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CineShelf.Wpf.Controls;

public sealed class RemoteImage : Image
{
    public static readonly DependencyProperty SourceUrlProperty =
        DependencyProperty.Register(
            nameof(SourceUrl),
            typeof(string),
            typeof(RemoteImage),
            new PropertyMetadata(null, OnSourceUrlChanged));

    public static readonly DependencyProperty DecodePixelWidthProperty =
        DependencyProperty.Register(
            nameof(DecodePixelWidth),
            typeof(int?),
            typeof(RemoteImage),
            new PropertyMetadata(null));

    public string? SourceUrl
    {
        get => (string?)GetValue(SourceUrlProperty);
        set => SetValue(SourceUrlProperty, value);
    }

    public int? DecodePixelWidth
    {
        get => (int?)GetValue(DecodePixelWidthProperty);
        set => SetValue(DecodePixelWidthProperty, value);
    }

    private static readonly HttpClient Http = CreateClient();
    private static readonly ConcurrentDictionary<string, ImageSource> Cache = new();

    private static HttpClient CreateClient()
    {
        var c = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        c.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "CineShelf/1.0");
        c.DefaultRequestHeaders.TryAddWithoutValidation("Accept", "image/jpeg,image/*;q=0.8,*/*;q=0.5");
        return c;
    }

    private static async void OnSourceUrlChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ctl = (RemoteImage)d;
        var url = e.NewValue as string;

        try
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                ctl.Source = null;
                return;
            }

            if (Cache.TryGetValue(url, out var cached))
            {
                ctl.Source = cached;
                return;
            }

            try
            {
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.UriSource = new Uri(url, UriKind.Absolute);
                bmp.CacheOption = BitmapCacheOption.OnLoad;          
                bmp.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
                if (ctl.DecodePixelWidth.HasValue) bmp.DecodePixelWidth = ctl.DecodePixelWidth.Value;
                bmp.EndInit();
                bmp.Freeze();

                ctl.Source = bmp;
                Cache[url] = bmp;
                return;
            }
            catch (Exception ex1)
            {
                System.Diagnostics.Debug.WriteLine($"[RemoteImage] UriSource failed: {ex1.Message} | {url}");
            }

            try
            {
                using var resp = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(true);
                resp.EnsureSuccessStatusCode();

                await using var net = await resp.Content.ReadAsStreamAsync().ConfigureAwait(true);
                using var ms = new MemoryStream();
                await net.CopyToAsync(ms).ConfigureAwait(true);
                ms.Position = 0;

                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.StreamSource = ms;
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.CreateOptions = BitmapCreateOptions.None;
                if (ctl.DecodePixelWidth.HasValue) bmp.DecodePixelWidth = ctl.DecodePixelWidth.Value;
                bmp.EndInit();
                bmp.Freeze();

                ctl.Source = bmp;
                Cache[url] = bmp;
            }
            catch (Exception ex2)
            {
                System.Diagnostics.Debug.WriteLine($"[RemoteImage] HTTP failed: {ex2.Message} | {url}");
                ctl.Source = null;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[RemoteImage] Fatal: {ex}");
        }
    }
}