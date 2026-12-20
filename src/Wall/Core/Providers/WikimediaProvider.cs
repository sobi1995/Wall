using System.Text.Json;
using Wall.Core.Models;
using Wall.Core.Services;

namespace Wall.Core.Providers;

public sealed class WikimediaProvider : IWallpaperProvider
{
    private readonly HttpGateway _http;
    private readonly SettingsService _settings;

    public WikimediaProvider(HttpGateway http, SettingsService settings)
    {
        _http = http;
        _settings = settings;
    }

    public string Id => "Wikimedia";
    public string DisplayName => "Wikimedia Commons";
    public bool RequiresApiKey => false;
    public bool IsEnabled => _settings.Current.WikimediaEnabled;

    public async Task<IReadOnlyList<WallpaperItem>> SearchAsync(SearchQuery query, CancellationToken ct)
    {
        var category = ResolveCategory(query);
        var text = !string.IsNullOrWhiteSpace(query.Text)
            ? query.Text.Trim()
            : category?.Query ?? "landscape wallpaper";
        var offset = Math.Max(0, (Math.Max(1, query.Page) - 1) * 20);
        var url = "https://commons.wikimedia.org/w/api.php?action=query&generator=search"
                  + $"&gsrsearch={Uri.EscapeDataString(text + " filetype:bitmap")}"
                  + "&gsrnamespace=6&gsrlimit=24"
                  + $"&gsroffset={offset}"
                  + "&prop=imageinfo&iiprop=url|size|mime&iiurlwidth=800&format=json";

        var json = await _http.GetStringAsync(url, "wikimedia", ct).ConfigureAwait(false);
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("query", out var root)
            || !root.TryGetProperty("pages", out var pages)
            || pages.ValueKind != JsonValueKind.Object)
            return [];

        var items = new List<WallpaperItem>();
        foreach (var page in pages.EnumerateObject())
        {
            var node = page.Value;
            if (!node.TryGetProperty("imageinfo", out var infos) || infos.GetArrayLength() == 0)
                continue;

            var info = infos[0];
            var mime = info.TryGetProperty("mime", out var mimeNode) ? mimeNode.GetString() ?? "" : "";
            if (mime is not ("image/jpeg" or "image/png" or "image/webp"))
                continue;

            var width = info.TryGetProperty("width", out var w) ? w.GetInt32() : 0;
            var height = info.TryGetProperty("height", out var h) ? h.GetInt32() : 0;
            if (width > 0 && height > 0 && width < height)
                continue;

            var full = info.TryGetProperty("url", out var fullNode) ? fullNode.GetString() ?? "" : "";
            var preview = info.TryGetProperty("thumburl", out var thumbNode) ? thumbNode.GetString() ?? full : full;
            if (string.IsNullOrWhiteSpace(full))
                continue;

            var pageId = node.TryGetProperty("pageid", out var idNode) ? idNode.GetInt32().ToString() : page.Name;
            var title = node.TryGetProperty("title", out var titleNode) ? titleNode.GetString() ?? pageId : pageId;
            if (title.StartsWith("File:", StringComparison.OrdinalIgnoreCase))
                title = title[5..];

            items.Add(new WallpaperItem
            {
                Id = $"wikimedia:{pageId}",
                ProviderId = Id,
                Title = title,
                Photographer = "Wikimedia Commons",
                PhotographerUrl = "https://commons.wikimedia.org",
                SourceUrl = info.TryGetProperty("descriptionurl", out var src) ? src.GetString() ?? full : full,
                PreviewUrl = preview,
                FullUrl = full,
                Width = width,
                Height = height,
                CategoryId = category?.Id ?? query.CategoryIds.FirstOrDefault() ?? "",
                FileType = mime,
                FileSize = info.TryGetProperty("size", out var sizeNode) ? sizeNode.GetInt64() : 0
            });
        }

        return items;
    }

    private static WallpaperCategory? ResolveCategory(SearchQuery query)
    {
        if (query.CategoryIds.Count == 1)
            return CategoryCatalog.Find(query.CategoryIds[0]);
        if (query.CategoryIds.Count == 0)
            return CategoryCatalog.Find("nature");
        var index = Math.Abs(query.Page) % query.CategoryIds.Count;
        if (query.Random)
            index = Random.Shared.Next(query.CategoryIds.Count);
        return CategoryCatalog.Find(query.CategoryIds[index]);
    }
}
