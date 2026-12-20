using Wall.Core.Models;
using Wall.Core.Services;

namespace Wall.Core.Providers;

public sealed class LocalFolderProvider : IWallpaperProvider
{
    private static readonly HashSet<string> Extensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".bmp", ".webp"
    };

    private readonly SettingsService _settings;

    public LocalFolderProvider(SettingsService settings) => _settings = settings;

    public string Id => "Local";
    public string DisplayName => "پوشه محلی";
    public bool RequiresApiKey => false;
    public bool IsEnabled => _settings.Current.LocalFolderEnabled && Directory.Exists(_settings.Current.LocalFolder);

    public Task<IReadOnlyList<WallpaperItem>> SearchAsync(SearchQuery query, CancellationToken ct)
    {
        var folder = _settings.Current.LocalFolder;
        if (!Directory.Exists(folder))
            return Task.FromResult<IReadOnlyList<WallpaperItem>>([]);

        var files = Directory.EnumerateFiles(folder, "*.*", SearchOption.AllDirectories)
            .Where(f => Extensions.Contains(Path.GetExtension(f)))
            .ToList();

        if (!string.IsNullOrWhiteSpace(query.Text))
            files = files.Where(f => Path.GetFileName(f).Contains(query.Text, StringComparison.OrdinalIgnoreCase)).ToList();

        if (query.Random)
            files = files.OrderBy(_ => Random.Shared.Next()).ToList();

        var page = files.Skip(Math.Max(0, query.Page - 1) * 24).Take(24);
        var items = page.Select(path => new WallpaperItem
        {
            Id = "local:" + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(path)))[..16],
            ProviderId = Id,
            Title = Path.GetFileNameWithoutExtension(path),
            Photographer = "Local",
            SourceUrl = path,
            PreviewUrl = path,
            FullUrl = path,
            LocalPath = path,
            CategoryId = "local"
        }).ToList();

        return Task.FromResult<IReadOnlyList<WallpaperItem>>(items);
    }
}
