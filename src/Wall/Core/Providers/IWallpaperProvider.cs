using Wall.Core.Models;

namespace Wall.Core.Providers;

public interface IWallpaperProvider
{
    string Id { get; }
    string DisplayName { get; }
    bool RequiresApiKey { get; }
    bool IsEnabled { get; }
    Task<IReadOnlyList<WallpaperItem>> SearchAsync(SearchQuery query, CancellationToken ct);
}

public interface ILiveWallpaperProvider
{
    // Reserved for future animated wallpaper sources.
    string Id { get; }
}
