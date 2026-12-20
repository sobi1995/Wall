using System.Runtime.InteropServices;
using Wall.Core.Models;
using Wall.Core.Native;
using Screen = System.Windows.Forms.Screen;

namespace Wall.Core.Services;

public sealed class MonitorService
{
    public IReadOnlyList<MonitorInfo> GetMonitors()
    {
        var screens = Screen.AllScreens;
        var comMonitors = TryReadComMonitors();
        var list = new List<MonitorInfo>();
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var screen in screens)
        {
            var match = comMonitors.FirstOrDefault(m =>
                !used.Contains(m.Id ?? "") && RectsClose(m.Rect, screen.Bounds.X, screen.Bounds.Y, screen.Bounds.Width, screen.Bounds.Height));

            if (match.Id is null)
            {
                match = comMonitors.FirstOrDefault(m =>
                    !used.Contains(m.Id ?? "")
                    && Math.Abs((m.Rect.Right - m.Rect.Left) - screen.Bounds.Width) <= 32
                    && Math.Abs((m.Rect.Bottom - m.Rect.Top) - screen.Bounds.Height) <= 32);
            }

            if (match.Id is null)
            {
                match = comMonitors.FirstOrDefault(m =>
                    !used.Contains(m.Id ?? "") && m.Rect.Right > m.Rect.Left);
            }

            if (!string.IsNullOrWhiteSpace(match.Id))
                used.Add(match.Id);

            list.Add(new MonitorInfo
            {
                Id = match.Id ?? screen.DeviceName,
                DeviceName = screen.DeviceName,
                DisplayName = screen.Primary ? Wall.Ui.Loc.Translate("PrimaryMonitor") : screen.DeviceName.Replace(@"\\.\", ""),
                X = screen.Bounds.X,
                Y = screen.Bounds.Y,
                Width = screen.Bounds.Width,
                Height = screen.Bounds.Height,
                IsPrimary = screen.Primary
            });
        }

        return list;
    }

    public (int X, int Y, int Width, int Height) GetVirtualDesktop()
    {
        var monitors = GetMonitors();
        if (monitors.Count == 0)
            return (0, 0, 1920, 1080);

        var left = monitors.Min(m => m.X);
        var top = monitors.Min(m => m.Y);
        var right = monitors.Max(m => m.X + m.Width);
        var bottom = monitors.Max(m => m.Y + m.Height);
        return (left, top, right - left, bottom - top);
    }

    private static bool RectsClose(NativeRect rect, int x, int y, int width, int height)
    {
        if (rect.Right <= rect.Left || rect.Bottom <= rect.Top)
            return false;
        return Math.Abs(rect.Left - x) <= 8
               && Math.Abs(rect.Top - y) <= 8
               && Math.Abs((rect.Right - rect.Left) - width) <= 16
               && Math.Abs((rect.Bottom - rect.Top) - height) <= 16;
    }

    private static List<(string? Id, NativeRect Rect)> TryReadComMonitors()
    {
        var result = new List<(string? Id, NativeRect Rect)>();
        IDesktopWallpaper? api = null;
        try
        {
            api = (IDesktopWallpaper)new DesktopWallpaperCoClass();
            api.GetMonitorDevicePathCount(out var count);
            for (uint i = 0; i < count; i++)
            {
                try
                {
                    api.GetMonitorDevicePathAt(i, out var id);
                    if (string.IsNullOrWhiteSpace(id))
                        continue;
                    api.GetMonitorRECT(id, out var rect);
                    result.Add((id, rect));
                }
                catch (COMException)
                {
                    // Disconnected slots can throw.
                }
            }
        }
        catch
        {
            // Fall back to WinForms screens.
        }
        finally
        {
            if (api is not null)
                Marshal.ReleaseComObject(api);
        }

        return result;
    }
}
