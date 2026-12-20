using System.Runtime.InteropServices;
using Wall.Core.Models;
using Wall.Core.Native;

namespace Wall.Core.Services;

public sealed class WallpaperEngine
{
    private readonly MonitorService _monitors;
    private readonly ImageComposer _composer;
    private readonly TransitionService _transitions;
    private readonly SettingsService _settings;
    private readonly CacheService _cache;
    private readonly DownloadService _downloads;
    private readonly LibraryStore _library;
    private readonly LogService _log;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public WallpaperItem? Current { get; private set; }
    public Dictionary<string, WallpaperItem> CurrentByMonitor { get; } = new(StringComparer.OrdinalIgnoreCase);

    public event EventHandler? Changed;

    public WallpaperEngine(
        MonitorService monitors,
        ImageComposer composer,
        TransitionService transitions,
        SettingsService settings,
        CacheService cache,
        DownloadService downloads,
        LibraryStore library,
        LogService log)
    {
        _monitors = monitors;
        _composer = composer;
        _transitions = transitions;
        _settings = settings;
        _cache = cache;
        _downloads = downloads;
        _library = library;
        _log = log;
    }

    public async Task ApplyAsync(WallpaperItem item, string? monitorId = null, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(true);
        try
        {
            var local = await _cache.EnsureLocalAsync(item, ct).ConfigureAwait(true);
            if (_settings.Current.DownloadWhenApplied)
            {
                try { await _downloads.DownloadAsync(item, ct).ConfigureAwait(true); }
                catch (Exception ex) { _log.Warn($"Auto-download failed: {ex.Message}"); }
            }

            var monitors = _monitors.GetMonitors();
            var isDualImage = string.Equals(item.CategoryId, "dual", StringComparison.OrdinalIgnoreCase)
                              || (item.Width > 0 && item.Height > 0 && (double)item.Width / item.Height >= 2.2);
            var layout = isDualImage && monitors.Count > 1
                ? MonitorLayoutMode.Span
                : _settings.Current.MonitorLayout;
            var frames = new List<(MonitorInfo Monitor, string ImagePath)>();

            if (layout == MonitorLayoutMode.Independent && monitorId is not null)
            {
                var monitor = monitors.FirstOrDefault(m => m.Id == monitorId) ?? monitors.First();
                var fit = GetFit(monitor.Id);
                var prepared = _composer.PrepareForMonitor(local, monitor, fit);
                frames.Add((monitor, prepared));
                await PlayTransitionAsync(frames).ConfigureAwait(true);
                ApplyIndependent(monitors, monitor.Id, prepared, item);
            }
            else if (layout == MonitorLayoutMode.Span)
            {
                var composed = monitors.Count > 1
                    ? _composer.ComposeSingleSpan(local, monitors)
                    : _composer.PrepareForMonitor(local, monitors[0], FitMode.Fill);
                foreach (var monitor in monitors)
                    frames.Add((monitor, composed));
                await PlayTransitionAsync(frames).ConfigureAwait(true);
                SetWallpaper(null, composed, DesktopWallpaperPosition.Span);
                foreach (var monitor in monitors)
                    CurrentByMonitor[monitor.Id] = item;
            }
            else if (layout == MonitorLayoutMode.Independent)
            {
                var parts = new List<(MonitorInfo Monitor, string ImagePath, FitMode Fit)>();
                foreach (var monitor in monitors)
                {
                    var fit = GetFit(monitor.Id);
                    var prepared = _composer.PrepareForMonitor(local, monitor, fit);
                    parts.Add((monitor, prepared, fit));
                    frames.Add((monitor, prepared));
                    CurrentByMonitor[monitor.Id] = item;
                }

                await PlayTransitionAsync(frames).ConfigureAwait(true);
                ApplyComposedIndependent(parts);
            }
            else
            {
                var parts = new List<(MonitorInfo Monitor, string ImagePath, FitMode Fit)>();
                foreach (var monitor in monitors)
                {
                    var fit = GetFit(monitor.Id);
                    var prepared = _composer.PrepareForMonitor(local, monitor, fit);
                    parts.Add((monitor, prepared, fit));
                    frames.Add((monitor, prepared));
                    CurrentByMonitor[monitor.Id] = item;
                }

                await PlayTransitionAsync(frames).ConfigureAwait(true);
                if (monitors.Count == 1)
                    SetWallpaper(null, parts[0].ImagePath, MapPosition(GetFit(monitors[0].Id)));
                else
                    ApplyComposedIndependent(parts);
            }

            Current = item;
            _settings.Update(s =>
            {
                s.CurrentWallpaperId = item.Id;
                s.RecentWallpaperIds.Remove(item.Id);
                s.RecentWallpaperIds.Insert(0, item.Id);
                if (s.RecentWallpaperIds.Count > s.RecentMemory)
                    s.RecentWallpaperIds = s.RecentWallpaperIds.Take(s.RecentMemory).ToList();
            });
            _library.AddHistory(item, monitorId);
            _log.Info($"Applied wallpaper {item.Id}");
            Changed?.Invoke(this, EventArgs.Empty);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task ApplyToMonitorAsync(WallpaperItem item, string monitorId, CancellationToken ct = default)
    {
        _settings.Current.MonitorLayout = MonitorLayoutMode.Independent;
        _settings.Save();
        await ApplyAsync(item, monitorId, ct).ConfigureAwait(true);
    }

    private void ApplyIndependent(IReadOnlyList<MonitorInfo> monitors, string changedId, string prepared, WallpaperItem item)
    {
        var parts = new List<(MonitorInfo Monitor, string ImagePath, FitMode Fit)>();
        foreach (var monitor in monitors)
        {
            if (monitor.Id == changedId)
            {
                parts.Add((monitor, prepared, GetFit(monitor.Id)));
                CurrentByMonitor[monitor.Id] = item;
                continue;
            }

            if (CurrentByMonitor.TryGetValue(monitor.Id, out var existing))
            {
                var path = existing.LocalPath;
                if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                    path = prepared;
                parts.Add((monitor, _composer.PrepareForMonitor(path, monitor, GetFit(monitor.Id)), GetFit(monitor.Id)));
            }
            else
            {
                parts.Add((monitor, prepared, GetFit(monitor.Id)));
            }
        }

        ApplyComposedIndependent(parts);
    }

    private void ApplyComposedIndependent(List<(MonitorInfo Monitor, string ImagePath, FitMode Fit)> parts)
    {
        if (parts.Count == 1)
        {
            SetWallpaper(parts[0].Monitor.Id, parts[0].ImagePath, MapPosition(parts[0].Fit));
            return;
        }

        // Windows applies one position globally, so each monitor is pre-rendered
        // and stitched into a single span canvas.
        var span = _composer.ComposeSpan(parts);
        SetWallpaper(null, span, DesktopWallpaperPosition.Span);
    }

    private async Task PlayTransitionAsync(List<(MonitorInfo Monitor, string ImagePath)> frames)
    {
        var settings = _settings.Current;
        if (!settings.AnimationsEnabled || settings.Animation == AnimationKind.None)
            return;

        try
        {
            await _transitions.PlayAsync(frames, settings.Animation, settings.AnimationDurationMs).ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            _log.Warn($"Transition skipped: {ex.Message}");
        }
    }

    private FitMode GetFit(string monitorId)
    {
        if (_settings.Current.MonitorFitModes.TryGetValue(monitorId, out var fit))
            return fit;
        return _settings.Current.DefaultFitMode;
    }

    private void SetWallpaper(string? monitorId, string path, DesktopWallpaperPosition position)
    {
        IDesktopWallpaper? api = null;
        try
        {
            api = (IDesktopWallpaper)new DesktopWallpaperCoClass();
            api.Enable(true);
            api.SetPosition(position);
            api.SetWallpaper(monitorId, path);
        }
        catch (Exception ex)
        {
            _log.Error("IDesktopWallpaper failed, falling back to SystemParametersInfo", ex);
            NativeMethods.SystemParametersInfo(20, 0, path, 0x01 | 0x02);
        }
        finally
        {
            if (api is not null)
                Marshal.ReleaseComObject(api);
        }
    }

    private static DesktopWallpaperPosition MapPosition(FitMode fit) => fit switch
    {
        FitMode.Fit => DesktopWallpaperPosition.Fit,
        FitMode.Stretch => DesktopWallpaperPosition.Stretch,
        FitMode.Center => DesktopWallpaperPosition.Center,
        FitMode.Span => DesktopWallpaperPosition.Span,
        _ => DesktopWallpaperPosition.Fill
    };
}
