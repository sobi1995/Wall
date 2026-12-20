using System.Text.Json;
using Wall.Core.Models;
using Wall.Core.Services;

namespace Wall.Core.Providers;

public sealed class NasaProvider : IWallpaperProvider
{
    private readonly HttpGateway _http;
    private readonly SettingsService _settings;

    public NasaProvider(HttpGateway http, SettingsService settings)
    {
        _http = http;
        _settings = settings;
    }

    public string Id => "NASA";
    public string DisplayName => "NASA Images";
    public bool RequiresApiKey => false;
    public bool IsEnabled => _settings.Current.NasaEnabled;

    public async Task<IReadOnlyList<WallpaperItem>> SearchAsync(SearchQuery query, CancellationToken ct)
    {
        var wantsSpace = query.CategoryIds.Count == 0
                         || query.CategoryIds.Contains("space", StringComparer.OrdinalIgnoreCase)
                         || (!string.IsNullOrWhiteSpace(query.Text) && query.Text.Contains("space", StringComparison.OrdinalIgnoreCase));

        if (!wantsSpace && string.IsNullOrWhiteSpace(query.Text))
            return [];

        var text = string.IsNullOrWhiteSpace(query.Text)
            ? (query.Random ? PickSpaceQuery() : "galaxy nebula earth")
            : query.Text.Trim();

        var url = $"https://images-api.nasa.gov/search?q={Uri.EscapeDataString(text)}&media_type=image&page={Math.Max(1, query.Page)}&page_size=24";
        var json = await _http.GetStringAsync(url, "nasa", ct).ConfigureAwait(false);
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("collection", out var collection)
            || !collection.TryGetProperty("items", out var items)
            || items.ValueKind != JsonValueKind.Array)
            return [];

        var results = new List<WallpaperItem>();
        foreach (var item in items.EnumerateArray())
        {
            if (!item.TryGetProperty("data", out var dataArr) || dataArr.GetArrayLength() == 0)
                continue;

            var data = dataArr[0];
            var nasaId = data.TryGetProperty("nasa_id", out var idNode) ? idNode.GetString() : null;
            if (string.IsNullOrWhiteSpace(nasaId))
                continue;

            string preview = "";
            string full = "";
            int width = 0, height = 0;
            if (item.TryGetProperty("links", out var links))
            {
                foreach (var link in links.EnumerateArray())
                {
                    var href = link.TryGetProperty("href", out var h) ? h.GetString() ?? "" : "";
                    var rel = link.TryGetProperty("rel", out var r) ? r.GetString() ?? "" : "";
                    if (rel == "preview" && string.IsNullOrEmpty(preview))
                        preview = href;
                    if (href.Contains("~large", StringComparison.OrdinalIgnoreCase) || href.Contains("~orig", StringComparison.OrdinalIgnoreCase))
                    {
                        full = href;
                        width = link.TryGetProperty("width", out var w) ? w.GetInt32() : width;
                        height = link.TryGetProperty("height", out var ht) ? ht.GetInt32() : height;
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(full))
                full = $"https://images-assets.nasa.gov/image/{nasaId}/{nasaId}~orig.jpg";
            if (string.IsNullOrWhiteSpace(preview))
                preview = full;

            if (width > 0 && height > 0 && (width < query.MinWidth || height < query.MinHeight) && width < 1600)
                continue;

            var creator = data.TryGetProperty("secondary_creator", out var c) ? c.GetString()
                : data.TryGetProperty("photographer", out var p) ? p.GetString()
                : "NASA";

            results.Add(new WallpaperItem
            {
                Id = $"nasa:{nasaId}",
                ProviderId = Id,
                Title = data.TryGetProperty("title", out var t) ? t.GetString() ?? nasaId : nasaId,
                Photographer = creator ?? "NASA",
                PhotographerUrl = "https://images.nasa.gov",
                SourceUrl = $"https://images.nasa.gov/details/{Uri.EscapeDataString(nasaId)}",
                PreviewUrl = preview,
                FullUrl = full,
                Width = width,
                Height = height,
                CategoryId = "space"
            });
        }

        return results;
    }

    private static string PickSpaceQuery()
    {
        string[] queries = ["galaxy", "nebula", "earth from space", "mars", "hubble", "moon", "saturn", "milky way"];
        return queries[Random.Shared.Next(queries.Length)];
    }
}
