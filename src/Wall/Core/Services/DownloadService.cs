using Wall.Core.Models;

namespace Wall.Core.Services;

public sealed class DownloadService
{
    private readonly CacheService _cache;
    private readonly LibraryStore _library;
    private readonly SettingsService _settings;
    private readonly LogService _log;

    public DownloadService(CacheService cache, LibraryStore library, SettingsService settings, LogService log)
    {
        _cache = cache;
        _library = library;
        _settings = settings;
        _log = log;
    }

    public async Task<string> DownloadAsync(WallpaperItem item, CancellationToken ct)
    {
        var existing = _library.GetDownloadPath(item.Id);
        if (!string.IsNullOrWhiteSpace(existing) && File.Exists(existing))
            return existing;

        var source = await _cache.EnsureLocalAsync(item, ct).ConfigureAwait(false);
        var folder = _settings.Current.DownloadFolder;
        Directory.CreateDirectory(folder);

        var ext = Path.GetExtension(source);
        if (string.IsNullOrWhiteSpace(ext))
            ext = ".jpg";

        var dest = Path.Combine(folder, Sanitize(item.Id) + ext);
        if (!File.Exists(dest))
            File.Copy(source, dest, overwrite: false);

        var bytes = new FileInfo(dest).Length;
        _library.RecordDownload(item, dest, bytes);
        item.LocalPath = dest;
        _log.Info($"Downloaded {item.Id} to {dest}");
        return dest;
    }

    public void Delete(DownloadRecord record)
    {
        try
        {
            if (File.Exists(record.Path))
                File.Delete(record.Path);
        }
        catch (Exception ex)
        {
            _log.Warn($"Could not delete {record.Path}: {ex.Message}");
        }

        _library.RemoveDownload(record.WallpaperId);
    }

    public long GetUsedBytes()
    {
        var folder = _settings.Current.DownloadFolder;
        if (!Directory.Exists(folder))
            return _library.GetDownloadBytes();
        return Directory.GetFiles(folder, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length);
    }

    private static string Sanitize(string id)
    {
        foreach (var c in Path.GetInvalidFileNameChars())
            id = id.Replace(c, '_');
        return id.Replace(':', '_');
    }
}
