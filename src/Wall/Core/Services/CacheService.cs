using Wall.Core.Models;

namespace Wall.Core.Services;

public sealed class CacheService
{
    private readonly HttpGateway _http;
    private readonly SettingsService _settings;
    private readonly LibraryStore _library;
    private readonly LogService _log;

    public CacheService(HttpGateway http, SettingsService settings, LibraryStore library, LogService log)
    {
        _http = http;
        _settings = settings;
        _library = library;
        _log = log;
    }

    public string GetCachePath(WallpaperItem item)
    {
        var ext = GuessExtension(item);
        return Path.Combine(AppPaths.CacheFolder, Sanitize(item.Id) + ext);
    }

    public string GetThumbPath(WallpaperItem item) =>
        Path.Combine(AppPaths.ThumbFolder, Sanitize(item.Id) + ".jpg");

    public async Task<string> EnsureLocalAsync(WallpaperItem item, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(item.LocalPath) && File.Exists(item.LocalPath))
            return item.LocalPath;

        var download = _library.GetDownloadPath(item.Id);
        if (!string.IsNullOrWhiteSpace(download) && File.Exists(download))
        {
            item.LocalPath = download;
            return download;
        }

        var cached = GetCachePath(item);
        if (File.Exists(cached) && new FileInfo(cached).Length > 0)
        {
            item.LocalPath = cached;
            return cached;
        }

        EnsureBandwidthAvailable(item.FileSize);
        var url = string.IsNullOrWhiteSpace(item.FullUrl) ? item.PreviewUrl : item.FullUrl;
        if (url.StartsWith("http", StringComparison.OrdinalIgnoreCase) == false)
        {
            if (File.Exists(url))
            {
                item.LocalPath = url;
                return url;
            }
            throw new WallpaperServiceException(Wall.Ui.Loc.Translate("InvalidPath"));
        }

        await _http.DownloadFileAsync(url, cached, item.ProviderId, ct).ConfigureAwait(false);
        var size = new FileInfo(cached).Length;
        _library.AddBandwidth(size);
        item.LocalPath = cached;
        item.CachedAt = DateTimeOffset.UtcNow;
        item.FileSize = size;
        _library.UpsertWallpaper(item);
        TrimCache();
        return cached;
    }

    public async Task EnsureThumbAsync(WallpaperItem item, CancellationToken ct)
    {
        var thumb = GetThumbPath(item);
        if (File.Exists(thumb) && new FileInfo(thumb).Length > 32)
            return;

        var url = item.PreviewUrl;
        if (string.IsNullOrWhiteSpace(url))
            return;

        try
        {
            if (url.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                await _http.DownloadFileAsync(url, thumb, item.ProviderId + "-thumb", ct).ConfigureAwait(false);
            else if (File.Exists(url))
                File.Copy(url, thumb, overwrite: true);
        }
        catch (Exception ex)
        {
            _log.Warn($"Thumbnail failed for {item.Id}: {ex.Message}");
        }
    }

    public long GetCacheBytes() => FolderSize(AppPaths.CacheFolder) + FolderSize(AppPaths.ThumbFolder) + FolderSize(AppPaths.PreparedFolder);

    public void ClearCache()
    {
        ClearFolder(AppPaths.CacheFolder);
        ClearFolder(AppPaths.ThumbFolder);
        ClearFolder(AppPaths.PreparedFolder);
        AppPaths.EnsureCreated();
    }

    public void TrimCache()
    {
        var limit = Math.Max(128, _settings.Current.CacheMaxMb) * 1024L * 1024L;
        var files = new DirectoryInfo(AppPaths.CacheFolder).Exists
            ? new DirectoryInfo(AppPaths.CacheFolder).GetFiles().OrderBy(f => f.LastAccessTimeUtc).ToList()
            : [];

        var total = GetCacheBytes();
        foreach (var file in files)
        {
            if (total <= limit)
                break;
            try
            {
                total -= file.Length;
                file.Delete();
            }
            catch (Exception ex)
            {
                _log.Warn($"Cache trim failed: {ex.Message}");
            }
        }
    }

    private void EnsureBandwidthAvailable(long upcoming)
    {
        var limitMb = _settings.Current.DailyBandwidthLimitMb;
        if (limitMb <= 0)
            return;

        var used = _library.GetTodayBandwidth();
        if (used + Math.Max(upcoming, 0) > limitMb * 1024L * 1024L)
            throw new WallpaperServiceException(Wall.Ui.Loc.Translate("BandwidthFull"));
    }

    private static string GuessExtension(WallpaperItem item)
    {
        if (item.FileType.Contains("png", StringComparison.OrdinalIgnoreCase) || item.FullUrl.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
            return ".png";
        if (item.FullUrl.EndsWith(".webp", StringComparison.OrdinalIgnoreCase))
            return ".webp";
        return ".jpg";
    }

    private static string Sanitize(string id)
    {
        foreach (var c in Path.GetInvalidFileNameChars())
            id = id.Replace(c, '_');
        return id.Replace(':', '_');
    }

    private static long FolderSize(string path) =>
        Directory.Exists(path) ? Directory.GetFiles(path, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length) : 0;

    private static void ClearFolder(string path)
    {
        if (!Directory.Exists(path))
            return;
        foreach (var file in Directory.GetFiles(path))
        {
            try { File.Delete(file); } catch { /* ignore locked files */ }
        }
    }
}
