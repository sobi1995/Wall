using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using Wall.Core.Models;
using Wall.Core.Native;
using Brushes = System.Windows.Media.Brushes;
using Image = System.Windows.Controls.Image;

namespace Wall.Core.Services;

public sealed class TransitionService
{
    public async Task PlayAsync(IReadOnlyList<(MonitorInfo Monitor, string ImagePath)> frames, AnimationKind kind, int durationMs)
    {
        if (kind == AnimationKind.None || durationMs <= 0 || frames.Count == 0)
            return;

        var windows = new List<Window>();
        try
        {
            foreach (var frame in frames)
            {
                var window = CreateOverlay(frame.Monitor, frame.ImagePath, kind, durationMs);
                windows.Add(window);
                window.Show();
            }

            await Task.Delay(durationMs + 40).ConfigureAwait(true);
        }
        finally
        {
            foreach (var window in windows)
            {
                try { window.Close(); } catch { /* overlay already closed */ }
            }
        }
    }

    private static Window CreateOverlay(MonitorInfo monitor, string imagePath, AnimationKind kind, int durationMs)
    {
        var image = new Image
        {
            Stretch = Stretch.Fill,
            Source = LoadBitmap(imagePath, monitor.Width)
        };

        var window = new Window
        {
            WindowStyle = WindowStyle.None,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false,
            Topmost = true,
            AllowsTransparency = true,
            Background = Brushes.Black,
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = 0,
            Top = 0,
            Width = 100,
            Height = 100,
            Content = image,
            Focusable = false,
            ShowActivated = false
        };

        window.SourceInitialized += (_, _) =>
        {
            var hwnd = new WindowInteropHelper(window).Handle;
            var ex = NativeMethods.GetWindowLong(hwnd, NativeMethods.GwlExStyle);
            NativeMethods.SetWindowLong(hwnd, NativeMethods.GwlExStyle, ex | NativeMethods.WsExToolWindow | NativeMethods.WsExNoActivate);
            NativeMethods.SetWindowPos(hwnd, new IntPtr(NativeMethods.HwndTopmost), monitor.X, monitor.Y, monitor.Width, monitor.Height,
                NativeMethods.SwpNoActivate | NativeMethods.SwpShowWindow);
        };

        window.Loaded += (_, _) =>
        {
            var animation = new DoubleAnimation
            {
                From = kind == AnimationKind.Fade ? 0 : 0.15,
                To = 1,
                Duration = TimeSpan.FromMilliseconds(durationMs),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseInOut }
            };
            image.BeginAnimation(UIElement.OpacityProperty, animation);
        };

        return window;
    }

    private static BitmapImage LoadBitmap(string path, int decodeWidth)
    {
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.UriSource = new Uri(path);
        bitmap.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
        if (decodeWidth > 0)
            bitmap.DecodePixelWidth = decodeWidth;
        bitmap.EndInit();
        bitmap.Freeze();
        return bitmap;
    }
}
