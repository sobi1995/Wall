using Wall.Core.Models;
using Wall.Core.Services;

namespace Wall.Core.Providers;

public sealed class PicsumProvider : IWallpaperProvider
{
    private readonly SettingsService _settings;

    public PicsumProvider(SettingsService settings)
    {
        _settings = settings;
    }

    public string Id => "Picsum";
    public string DisplayName => "Lorem Picsum";
    public bool RequiresApiKey => false;
    public bool IsEnabled => _settings.Current.PicsumEnabled;

    public Task<IReadOnlyList<WallpaperItem>> SearchAsync(SearchQuery query, CancellationToken ct)
    {
        var category = ResolveCategory(query);
        var seedBase = category?.Id ?? "wall";
        var page = Math.Max(1, query.Page);
        var items = new List<WallpaperItem>();

        for (var i = 0; i < 12; i++)
        {
            var seed = $"{seedBase}-{page}-{i}";
            var width = 1920;
            var height = 1080;
            items.Add(new WallpaperItem
            {
                Id = $"picsum:{seed}",
                ProviderId = Id,
                Title = $"{category?.TitleEn ?? "Photo"} {page}-{i + 1}",
                Photographer = "Lorem Picsum",
                PhotographerUrl = "https://picsum.photos",
                SourceUrl = $"https://picsum.photos/seed/{Uri.EscapeDataString(seed)}/{width}/{height}",
                PreviewUrl = $"https://picsum.photos/seed/{Uri.EscapeDataString(seed)}/640/360",
                FullUrl = $"https://picsum.photos/seed/{Uri.EscapeDataString(seed)}/{width}/{height}",
                Width = width,
                Height = height,
                CategoryId = category?.Id ?? "",
                FileType = "image/jpeg"
            });
        }

        return Task.FromResult<IReadOnlyList<WallpaperItem>>(items);
    }

    private static WallpaperCategory? ResolveCategory(SearchQuery query)
    {
        if (query.CategoryIds.Count == 1)
            return CategoryCatalog.Find(query.CategoryIds[0]);
        if (query.CategoryIds.Count == 0)
            return CategoryCatalog.Find("nature");
        var index = query.Random ? Random.Shared.Next(query.CategoryIds.Count) : Math.Abs(query.Page) % query.CategoryIds.Count;
        return CategoryCatalog.Find(query.CategoryIds[index]);
    }
}
