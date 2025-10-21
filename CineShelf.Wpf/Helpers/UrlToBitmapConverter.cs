using System;
using System.Globalization;
using System.Net.Cache;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace CineShelf.Wpf.Helpers;

public sealed class UrlToBitmapConverter : IValueConverter
{
    public int? DecodePixelWidth { get; set; } = 342;
    public int? DecodePixelHeight { get; set; }

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var s = value as string;
        if (string.IsNullOrWhiteSpace(s)) return null;

        try
        {
            var uri = new Uri(s, UriKind.Absolute);
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.UriSource = uri;
            bmp.CreateOptions = BitmapCreateOptions.DelayCreation;
            bmp.CacheOption = BitmapCacheOption.OnDemand;
            bmp.UriCachePolicy = new RequestCachePolicy(RequestCacheLevel.Default);
            if (DecodePixelWidth.HasValue) bmp.DecodePixelWidth = DecodePixelWidth.Value;
            if (DecodePixelHeight.HasValue) bmp.DecodePixelHeight = DecodePixelHeight.Value;
            bmp.EndInit();
            bmp.Freeze();
            return bmp;
        }
        catch
        {
            return null;
        }
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}