using Wall.Core.Models;
using Wall.Core.Services;

namespace Wall.Core.Providers;

public sealed class ProviderRegistry
{
    private readonly List<IWallpaperProvider> _providers;
    private readonly LibraryStore _library;
    private readonly LogService _log;
    private readonly HttpGateway _http;

    public ProviderRegistry(IEnumerable<IWallpaperProvider> providers, LibraryStore library, LogService log, HttpGateway http)
    {
        _providers = providers.ToList();
        _library = library;
        _log = log;
        _http = http;
    }

    public IReadOnlyList<IWallpaperProvider> All => _providers;

    public async Task<IReadOnlyList<WallpaperItem>> SearchAsync(SearchQuery query, CancellationToken ct)
    {
        // Never return low-resolution photos, regardless of the saved settings.
        query.MinWidth = Math.Max(query.MinWidth, 1920);
        query.MinHeight = Math.Max(query.MinHeight, 1080);

        var enabled = _providers.Where(p => p.IsEnabled && p.Id != "Picsum").ToList();
        if (enabled.Count == 0)
            enabled = _providers.Where(p => p.Id is "Wallhaven" or "Wikimedia").ToList();

        if (!_http.IsOnline)
        {
            _log.Warn("Offline: using cached wallpapers");
            return FilterLocal(_library.GetCachedByCategories(query.CategoryIds), query);
        }

        var tasks = enabled.Select(async provider =>
        {
            try
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
                timeout.CancelAfter(TimeSpan.FromSeconds(12));
                return await provider.SearchAsync(query, timeout.Token).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _log.Error($"Provider {provider.Id} failed", ex);
                return (IReadOnlyList<WallpaperItem>)[];
            }
        });

        var pages = await Task.WhenAll(tasks).ConfigureAwait(false);
        var merged = pages.SelectMany(x => x)
            .GroupBy(x => x.Id)
            .Select(g => g.First())
            .Where(item => Matches(item, query))
            .ToList();

        foreach (var item in merged)
            _library.UpsertWallpaper(item);

        if (merged.Count == 0 && Math.Max(1, query.Page) <= 1
            && !query.DualMonitor && !query.Anime
            && !query.CategoryIds.Contains("dual", StringComparer.OrdinalIgnoreCase)
            && !query.CategoryIds.Contains("anime", StringComparer.OrdinalIgnoreCase))
        {
            var picsum = _providers.FirstOrDefault(p => p.Id == "Picsum" && p.IsEnabled);
            if (picsum is not null)
            {
                try
                {
                    merged = (await picsum.SearchAsync(query, ct).ConfigureAwait(false))
                        .Where(item => Matches(item, query))
                        .ToList();
                }
                catch (Exception ex)
                {
                    _log.Error("Picsum fallback failed", ex);
                }
            }
        }

        if (merged.Count == 0 && Math.Max(1, query.Page) <= 1)
        {
            _log.Warn("Providers returned no images, falling back to cache");
            return FilterLocal(_library.GetCachedByCategories(query.CategoryIds), query);
        }

        return query.Random ? merged.OrderBy(_ => Random.Shared.Next()).ToList() : merged;
    }

    public async Task<WallpaperItem?> GetCoverAsync(string categoryId, CancellationToken ct, IReadOnlyCollection<string>? excludeIds = null)
    {
        var query = new SearchQuery
        {
            CategoryIds = [categoryId],
            MinWidth = string.Equals(categoryId, "dual", StringComparison.OrdinalIgnoreCase) ? 2560 : 640,
            MinHeight = 360,
            Page = 1,
            DualMonitor = string.Equals(categoryId, "dual", StringComparison.OrdinalIgnoreCase),
            Anime = string.Equals(categoryId, "anime", StringComparison.OrdinalIgnoreCase)
        };
        var skip = excludeIds is null
            ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            : new HashSet<string>(excludeIds, StringComparer.OrdinalIgnoreCase);

        foreach (var cached in FilterLocal(_library.GetCachedByCategories([categoryId]), query))
        {
            if (skip.Add(cached.Id))
                return cached;
        }

        foreach (var id in new[] { "NASA", "Wallhaven", "Wikimedia", "Picsum" })
        {
            if (id == "NASA" && !string.Equals(categoryId, "space", StringComparison.OrdinalIgnoreCase))
                continue;
            if (id == "Picsum" && categoryId is "dual" or "anime")
                continue;

            var provider = _providers.FirstOrDefault(p => p.Id == id && (p.IsEnabled || id == "Picsum"));
            if (provider is null)
                continue;

            try
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
                timeout.CancelAfter(TimeSpan.FromSeconds(12));
                var items = await provider.SearchAsync(query, timeout.Token).ConfigureAwait(false);
                var item = items.FirstOrDefault(x => Matches(x, query) && skip.Add(x.Id));
                if (item is null)
                    continue;
                _library.UpsertWallpaper(item);
                return item;
            }
            catch (Exception ex)
            {
                _log.Warn($"Cover search failed on {id} for {categoryId}: {ex.Message}");
            }
        }

        return null;
    }

    public async Task<WallpaperItem?> GetRandomAsync(SearchQuery query, IReadOnlyCollection<string> recentIds, CancellationToken ct)
    {
        query.Random = true;
        var seen = new HashSet<string>(recentIds, StringComparer.OrdinalIgnoreCase);
        var pages = Enumerable.Range(1, 12).OrderBy(_ => Random.Shared.Next()).Take(5).ToList();
        WallpaperItem? fallback = null;

        foreach (var page in pages)
        {
            query.Page = page;
            var items = await SearchAsync(query, ct).ConfigureAwait(false);
            fallback ??= items.FirstOrDefault();
            var fresh = items.FirstOrDefault(x => !seen.Contains(x.Id));
            if (fresh is not null)
                return fresh;
        }

        return fallback;
    }

    private static IReadOnlyList<WallpaperItem> FilterLocal(IReadOnlyList<WallpaperItem> items, SearchQuery query) =>
        items.Where(item => Matches(item, query)).ToList();

    private static bool Matches(WallpaperItem item, SearchQuery query)
    {
        // Only high-quality images: every result must meet the full minimum resolution.
        if (item.Width > 0 && item.Height > 0)
        {
            if (item.Width < query.MinWidth || item.Height < query.MinHeight)
                return false;
            if (item.Width < item.Height)
                return false;
            if (query.DualMonitor || query.CategoryIds.Contains("dual", StringComparer.OrdinalIgnoreCase))
            {
                var ratio = item.Height == 0 ? 0 : (double)item.Width / item.Height;
                if (ratio < 2.2)
                    return false;
            }
        }
        else if (!item.ProviderId.Equals("Local", StringComparison.OrdinalIgnoreCase))
        {
            // Online results without a known resolution can't be verified as high quality.
            return false;
        }

        if (!string.IsNullOrWhiteSpace(query.Text)
            && item.Title.Contains(query.Text, StringComparison.OrdinalIgnoreCase) == false
            && item.Photographer.Contains(query.Text, StringComparison.OrdinalIgnoreCase) == false
            && item.CategoryId.Contains(query.Text, StringComparison.OrdinalIgnoreCase) == false
            && item.ProviderId.Equals("Local", StringComparison.OrdinalIgnoreCase) == false)
        {
            // Online providers already searched by text; keep their results.
        }

        return true;
    }
}
