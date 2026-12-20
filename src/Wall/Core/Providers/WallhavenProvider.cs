using System.Text.Json;
using Wall.Core.Models;
using Wall.Core.Services;

namespace Wall.Core.Providers;

public sealed class WallhavenProvider : IWallpaperProvider
{
    private readonly HttpGateway _http;
    private readonly SettingsService _settings;

    public WallhavenProvider(HttpGateway http, SettingsService settings)
    {
        _http = http;
        _settings = settings;
    }

    public string Id => "Wallhaven";
    public string DisplayName => "Wallhaven";
    public bool RequiresApiKey => false;
    public bool IsEnabled => _settings.Current.WallhavenEnabled;

    public async Task<IReadOnlyList<WallpaperItem>> SearchAsync(SearchQuery query, CancellationToken ct)
    {
        var category = ResolveCategory(query);
        var anime = query.Anime || string.Equals(category?.Id, "anime", StringComparison.OrdinalIgnoreCase);
        var dual = query.DualMonitor || string.Equals(category?.Id, "dual", StringComparison.OrdinalIgnoreCase);
        var q = dual ? "ultrawide" : anime ? "" : BuildQuery(query, category);
        var url = "https://wallhaven.cc/api/v1/search?purity=100"
                  + $"&categories={(anime ? "010" : "111")}"
                  + (string.IsNullOrWhiteSpace(q) ? "" : $"&q={Uri.EscapeDataString(q)}")
                  + $"&page={Math.Max(1, query.Page)}"
                  + $"&atleast={(dual ? "2560x1080" : $"{Math.Max(1280, query.MinWidth)}x{Math.Max(720, query.MinHeight)}")}"
                  + $"&sorting={(query.Random ? "random" : "toplist")}"
                  + (query.Random ? "" : "&topRange=1M");

        var ratio = dual ? "32x9,21x9" : anime ? "16x9,16x10,21x9" : MapRatio(query.AspectRatio);
        if (!string.IsNullOrWhiteSpace(ratio))
            url += $"&ratios={ratio}";

        var key = _settings.GetWallhavenApiKey();
        if (!string.IsNullOrWhiteSpace(key))
            url += $"&apikey={Uri.EscapeDataString(key)}";

        var json = await _http.GetStringAsync(url, "wallhaven", ct).ConfigureAwait(false);
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array)
            return [];

        var items = new List<WallpaperItem>();
        foreach (var node in data.EnumerateArray())
        {
            var id = node.GetProperty("id").GetString() ?? Guid.NewGuid().ToString("N");
            var thumbs = node.GetProperty("thumbs");
            items.Add(new WallpaperItem
            {
                Id = $"wallhaven:{id}",
                ProviderId = Id,
                Title = $"Wallhaven {id}",
                Photographer = "Wallhaven",
                PhotographerUrl = "https://wallhaven.cc",
                SourceUrl = node.GetProperty("url").GetString() ?? $"https://wallhaven.cc/w/{id}",
                PreviewUrl = thumbs.GetProperty("large").GetString() ?? thumbs.GetProperty("small").GetString() ?? "",
                FullUrl = node.GetProperty("path").GetString() ?? "",
                Width = node.GetProperty("dimension_x").GetInt32(),
                Height = node.GetProperty("dimension_y").GetInt32(),
                CategoryId = category?.Id ?? query.CategoryIds.FirstOrDefault() ?? "",
                FileType = node.TryGetProperty("file_type", out var ft) ? ft.GetString() ?? "image/jpeg" : "image/jpeg",
                FileSize = node.TryGetProperty("file_size", out var fs) ? fs.GetInt64() : 0
            });
        }

        return items;
    }

    private static WallpaperCategory? ResolveCategory(SearchQuery query)
    {
        if (!string.IsNullOrWhiteSpace(query.Text))
            return query.CategoryIds.Count == 1 ? CategoryCatalog.Find(query.CategoryIds[0]) : null;
        if (query.CategoryIds.Count == 0)
            return CategoryCatalog.Find("nature");
        var index = Math.Abs(query.Page + query.CategoryIds.Count) % query.CategoryIds.Count;
        if (query.Random)
            index = Random.Shared.Next(query.CategoryIds.Count);
        return CategoryCatalog.Find(query.CategoryIds[index]);
    }

    private static string BuildQuery(SearchQuery query, WallpaperCategory? category)
    {
        if (!string.IsNullOrWhiteSpace(query.Text))
            return query.Text.Trim();
        return category?.Query ?? "landscape";
    }

    private static string? MapRatio(string? filter) => filter switch
    {
        "16:9" => "16x9",
        "16:10" => "16x10",
        "21:9" => "21x9",
        "4:3" => "4x3",
        "9:16" => "9x16",
        _ => null
    };
}
