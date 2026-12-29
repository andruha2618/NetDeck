using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
namespace RiftManager.App;
internal static class RiftDialog
{
    public static void Attach(Window window)
    {
        if (window.Content is not FrameworkElement content) return;
        window.WindowStyle = WindowStyle.None; window.AllowsTransparency = true; window.Background = Brushes.Transparent;
        window.ResizeMode = ResizeMode.NoResize; window.ShowInTaskbar = false;
        window.FontFamily = new FontFamily(new Uri("pack://application:,,,/"), "./Fonts/#Manrope");
        window.Content = null;
        var translate = new TranslateTransform();
        var surface = new Border { CornerRadius = new CornerRadius(18), BorderThickness = new Thickness(1), Child = content, RenderTransform = translate, SnapsToDevicePixels = true };
        surface.SetResourceReference(Border.BackgroundProperty, "RiftSurface"); surface.SetResourceReference(Border.BorderBrushProperty, "RiftBorder");
        var host = new Grid(); host.Children.Add(surface); window.Content = host;
        surface.PreviewMouseLeftButtonDown += (_, e) =>
        {
            if (e.OriginalSource is TextBlock source && !Interactive(source, surface) && Mouse.LeftButton == MouseButtonState.Pressed && e.GetPosition(surface).Y < 64) window.DragMove();
        };
        window.ContentRendered += (_, _) =>
        {
            if (!SystemParameters.ClientAreaAnimation) return;
            surface.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(140)));
            translate.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(8, 0, TimeSpan.FromMilliseconds(140)) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } });
        };
        bool completing = false;
        window.Loaded += (_, _) => window.Closing += (_, e) =>
        {
            if (e.Cancel || completing || !SystemParameters.ClientAreaAnimation) return;
            e.Cancel = true; completing = true; bool? result = window.DialogResult;
            var fade = new DoubleAnimation(surface.Opacity, 0, TimeSpan.FromMilliseconds(100));
            fade.Completed += (_, _) => { if (result.HasValue) window.DialogResult = result; else window.Close(); };
            surface.BeginAnimation(UIElement.OpacityProperty, fade);
        };
    }
    private static bool Interactive(DependencyObject source, DependencyObject boundary)
    {
        for (DependencyObject? node = source; node != null && node != boundary; node = VisualTreeHelper.GetParent(node))
            if (node is ButtonBase or TextBoxBase or PasswordBox or Selector) return true;
        return false;
    }
}
