using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace CineShelf.Wpf.Helpers;

public static class HorizontalScrollBehavior
{
    public static readonly DependencyProperty EnableWheelScrollProperty =
        DependencyProperty.RegisterAttached(
            "EnableWheelScroll",
            typeof(bool),
            typeof(HorizontalScrollBehavior),
            new PropertyMetadata(false, OnEnableWheelScrollChanged));

    public static void SetEnableWheelScroll(DependencyObject d, bool value) =>
        d.SetValue(EnableWheelScrollProperty, value);

    public static bool GetEnableWheelScroll(DependencyObject d) =>
        (bool)d.GetValue(EnableWheelScrollProperty);

    private static void OnEnableWheelScrollChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not UIElement ui) return;

        ui.PreviewMouseWheel -= OnPreviewMouseWheel;

        if ((bool)e.NewValue)
        {
            ui.PreviewMouseWheel += OnPreviewMouseWheel;
        }
    }

    private static void OnPreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (sender is not UIElement ui) return;

        var sv = FindScrollViewer(ui);
        if (sv is null) return;

        var delta = e.Delta > 0 ? -60 : 60; 
        sv.ScrollToHorizontalOffset(sv.HorizontalOffset + delta);
        e.Handled = true;
    }

    private static ScrollViewer? FindScrollViewer(DependencyObject root)
    {
        if (root is ScrollViewer s) return s;

        var count = VisualTreeHelper.GetChildrenCount(root);
        for (int i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            var sv = FindScrollViewer(child);
            if (sv != null) return sv;
        }
        return null;
    }
}