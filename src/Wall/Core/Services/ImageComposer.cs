using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using Wall.Core.Models;

namespace Wall.Core.Services;

public sealed class ImageComposer
{
    public string PrepareForMonitor(string sourcePath, MonitorInfo monitor, FitMode fit)
    {
        var dest = Path.Combine(AppPaths.PreparedFolder, $"{Hash(sourcePath + monitor.Id + fit)}_{monitor.Width}x{monitor.Height}_{fit}.jpg");
        if (File.Exists(dest))
            return dest;

        Directory.CreateDirectory(AppPaths.PreparedFolder);
        using var source = LoadUnlocked(sourcePath);
        using var canvas = new Bitmap(monitor.Width, monitor.Height, PixelFormat.Format24bppRgb);
        using (var g = Graphics.FromImage(canvas))
        {
            Configure(g);
            g.Clear(Color.Black);
            DrawFitted(g, source, new Rectangle(0, 0, monitor.Width, monitor.Height), fit == FitMode.Span ? FitMode.Fill : fit);
        }

        SaveJpeg(canvas, dest);
        return dest;
    }

    public string ComposeSpan(IReadOnlyList<(MonitorInfo Monitor, string ImagePath, FitMode Fit)> parts)
    {
        var left = parts.Min(p => p.Monitor.X);
        var top = parts.Min(p => p.Monitor.Y);
        var right = parts.Max(p => p.Monitor.X + p.Monitor.Width);
        var bottom = parts.Max(p => p.Monitor.Y + p.Monitor.Height);
        var width = Math.Max(1, right - left);
        var height = Math.Max(1, bottom - top);

        var key = string.Join("|", parts.Select(p => $"{p.ImagePath}:{p.Monitor.Id}:{p.Fit}:{p.Monitor.X},{p.Monitor.Y}"));
        var dest = Path.Combine(AppPaths.PreparedFolder, $"span_{Hash(key)}_{width}x{height}.jpg");
        if (File.Exists(dest))
            return dest;

        using var canvas = new Bitmap(width, height, PixelFormat.Format24bppRgb);
        using (var g = Graphics.FromImage(canvas))
        {
            Configure(g);
            g.Clear(Color.Black);
            foreach (var part in parts)
            {
                using var source = LoadUnlocked(part.ImagePath);
                var target = new Rectangle(part.Monitor.X - left, part.Monitor.Y - top, part.Monitor.Width, part.Monitor.Height);
                DrawFitted(g, source, target, part.Fit == FitMode.Span ? FitMode.Fill : part.Fit);
            }
        }

        SaveJpeg(canvas, dest);
        return dest;
    }

    public string ComposeSingleSpan(string sourcePath, IReadOnlyList<MonitorInfo> monitors)
    {
        var left = monitors.Min(m => m.X);
        var top = monitors.Min(m => m.Y);
        var right = monitors.Max(m => m.X + m.Width);
        var bottom = monitors.Max(m => m.Y + m.Height);
        var width = Math.Max(1, right - left);
        var height = Math.Max(1, bottom - top);
        var dest = Path.Combine(AppPaths.PreparedFolder, $"spanall_{Hash(sourcePath + width + "x" + height)}_{width}x{height}.jpg");
        if (File.Exists(dest))
            return dest;

        using var source = LoadUnlocked(sourcePath);
        using var canvas = new Bitmap(width, height, PixelFormat.Format24bppRgb);
        using (var g = Graphics.FromImage(canvas))
        {
            Configure(g);
            g.Clear(Color.Black);
            DrawFitted(g, source, new Rectangle(0, 0, width, height), FitMode.Fill);
        }

        SaveJpeg(canvas, dest);
        return dest;
    }

    public string CreateColorWallpaper(string hex1, string? hex2 = null, int width = 3840, int height = 2160)
    {
        var c1 = ParseHex(hex1, Color.FromArgb(17, 18, 21));
        var hasSecond = !string.IsNullOrWhiteSpace(hex2);
        var c2 = hasSecond ? ParseHex(hex2!, c1) : c1;
        var key = $"{c1.R:X2}{c1.G:X2}{c1.B:X2}_{(hasSecond ? $"{c2.R:X2}{c2.G:X2}{c2.B:X2}" : "solid")}_{width}x{height}";
        var dest = Path.Combine(AppPaths.PreparedFolder, $"color_{key}.jpg");
        if (File.Exists(dest))
            return dest;

        Directory.CreateDirectory(AppPaths.PreparedFolder);
        using var canvas = new Bitmap(width, height, PixelFormat.Format24bppRgb);
        using (var g = Graphics.FromImage(canvas))
        {
            Configure(g);
            if (hasSecond && c2 != c1)
            {
                using var brush = new LinearGradientBrush(new Rectangle(0, 0, width, height), c1, c2, 35f);
                g.FillRectangle(brush, 0, 0, width, height);
            }
            else
            {
                g.Clear(c1);
            }
        }

        SaveJpeg(canvas, dest);
        return dest;
    }

    private static Color ParseHex(string hex, Color fallback)
    {
        try
        {
            var clean = hex.Trim();
            if (!clean.StartsWith('#'))
                clean = "#" + clean;
            return ColorTranslator.FromHtml(clean);
        }
        catch
        {
            return fallback;
        }
    }

    private static Bitmap LoadUnlocked(string path)
    {
        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var image = Image.FromStream(fs);
        return new Bitmap(image);
    }

    private static void Configure(Graphics g)
    {
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.SmoothingMode = SmoothingMode.HighQuality;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.CompositingQuality = CompositingQuality.HighQuality;
    }

    private static void DrawFitted(Graphics g, Image source, Rectangle target, FitMode fit)
    {
        switch (fit)
        {
            case FitMode.Stretch:
                g.DrawImage(source, target);
                break;
            case FitMode.Center:
            {
                var x = target.X + (target.Width - source.Width) / 2;
                var y = target.Y + (target.Height - source.Height) / 2;
                g.SetClip(target);
                g.DrawImage(source, x, y, source.Width, source.Height);
                g.ResetClip();
                break;
            }
            case FitMode.Fit:
            {
                var scale = Math.Min((double)target.Width / source.Width, (double)target.Height / source.Height);
                var w = Math.Max(1, (int)Math.Round(source.Width * scale));
                var h = Math.Max(1, (int)Math.Round(source.Height * scale));
                var x = target.X + (target.Width - w) / 2;
                var y = target.Y + (target.Height - h) / 2;
                g.DrawImage(source, x, y, w, h);
                break;
            }
            default:
            {
                var scale = Math.Max((double)target.Width / source.Width, (double)target.Height / source.Height);
                var w = Math.Max(1, (int)Math.Round(source.Width * scale));
                var h = Math.Max(1, (int)Math.Round(source.Height * scale));
                var x = target.X + (target.Width - w) / 2;
                var y = target.Y + (target.Height - h) / 2;
                g.SetClip(target);
                g.DrawImage(source, x, y, w, h);
                g.ResetClip();
                break;
            }
        }
    }

    private static void SaveJpeg(Bitmap bitmap, string path)
    {
        var codec = ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid);
        using var encoder = new EncoderParameters(1);
        encoder.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 90L);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + ".tmp";
        bitmap.Save(temp, codec, encoder);
        if (File.Exists(path))
            File.Delete(path);
        File.Move(temp, path);
    }

    private static string Hash(string value)
    {
        var stamp = "";
        try
        {
            var path = value.Split('|', ':')[0];
            if (File.Exists(path))
                stamp = File.GetLastWriteTimeUtc(path).Ticks.ToString();
        }
        catch
        {
            // Hash still works without a timestamp.
        }

        var bytes = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(value + stamp));
        return Convert.ToHexString(bytes)[..16];
    }
}
